using System;
using System.Drawing;
using System.Drawing.Imaging;
using UOPilotNew;

// Smoke sintético do RegionChangeDetector (alarme de batalha): baseline LockBits,
// idêntico, brilho, diferença < 32, limiar percentual e mismatch de dimensão.
class ToolsVisionSmoke {
    static Bitmap Gray(int w, int h, byte value) {
        Bitmap b = new Bitmap(w, h, PixelFormat.Format24bppRgb);
        using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.FromArgb(value, value, value));
        return b;
    }
    static Bitmap GrayWithPixels(int w, int h, byte value, byte changed, params Point[] pixels) {
        Bitmap b = Gray(w, h, value);
        for (int i = 0; i < pixels.Length; i++) b.SetPixel(pixels[i].X, pixels[i].Y, Color.FromArgb(changed, changed, changed));
        return b;
    }
    static void Need(bool v, string m) { if (!v) throw new Exception(m); }
    static int Main() {
        try {
            // Baseline: luminância (R*30+G*59+B*11)/100 do cinza 128 = 128.
            Bitmap baseBmp = Gray(20, 20, 128);
            byte[] baseline = RegionChangeDetector.CaptureBaseline(baseBmp);
            Need(baseline != null && baseline.Length == 400, "baseline tamanho errado");
            Need(baseline[0] == 128 && baseline[399] == 128, "luminância do baseline errada");
            int changed; string error;
            // Idêntico não dispara.
            Bitmap same = Gray(20, 20, 128);
            Need(!RegionChangeDetector.HasSignificantChange(same, baseline, 20, 20, 0.1, out changed, out error) && changed == 0, "captura idêntica disparou mudança");
            Need(error.Length == 0, "erro inesperado na captura idêntica: " + error);
            // Mudança grande (5 pixels +72 de luminância => 0,25% >= 0,1%) dispara.
            Bitmap big = GrayWithPixels(20, 20, 128, 200, new Point(1, 1), new Point(2, 2), new Point(3, 3), new Point(4, 4), new Point(5, 5));
            Need(RegionChangeDetector.HasSignificantChange(big, baseline, 20, 20, 0.1, out changed, out error) && changed == 5, "mudança grande não detectada");
            // Ruído pequeno (< 32 de luminância) não conta pixel.
            Bitmap small = GrayWithPixels(20, 20, 128, 138, new Point(1, 1));
            Need(!RegionChangeDetector.HasSignificantChange(small, baseline, 20, 20, 0.1, out changed, out error) && changed == 0, "ruído < 32 contou pixel");
            // Pixels alterados abaixo do limiar percentual não são significativos.
            Bitmap one = GrayWithPixels(20, 20, 128, 200, new Point(1, 1));
            Need(!RegionChangeDetector.HasSignificantChange(one, baseline, 20, 20, 1.0, out changed, out error) && changed == 1, "percentual abaixo do limiar foi significativo");
            // thresholdPercent <= 0 aceita qualquer pixel alterado.
            Need(RegionChangeDetector.HasSignificantChange(one, baseline, 20, 20, 0, out changed, out error) && changed == 1, "threshold 0 não aceitou pixel alterado");
            // Dimensões divergentes do baseline dão erro.
            Need(!RegionChangeDetector.HasSignificantChange(same, baseline, 10, 10, 0.1, out changed, out error) && error.Length > 0, "mismatch de dimensão não deu erro");
            // Captura atual ausente / baseline ausente falham sem crash.
            Need(!RegionChangeDetector.HasSignificantChange(null, baseline, 20, 20, 0.1, out changed, out error), "captura nula não falhou");
            Need(!RegionChangeDetector.HasSignificantChange(same, new byte[0], 20, 20, 0.1, out changed, out error), "baseline vazio não falhou");
            // Baseline de imagem nula retorna vazio.
            Need(RegionChangeDetector.CaptureBaseline(null).Length == 0, "baseline nulo não retornou vazio");
            // Regressão: imagens 32bpp ARGB (como fotos PNG com alpha) devem calibrar
            // sem exceção — o CaptureBaseline descartava a cópia 24bpp no finally e
            // depois acessava Width/Height → ArgumentException.
            Bitmap argb = new Bitmap(24, 20, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(argb)) {
                g.Clear(Color.Transparent);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 90, 40))) g.FillRectangle(b, 6, 5, 12, 10);
            }
            string calError;
            FoodCalibration argbCal = FoodTemplateMatcher.Calibrate(argb, 800, 600, out calError);
            Need(argbCal != null && argbCal.Set, "template 32bpp ARGB não calibrou: " + calError);
            // FoodTemplateMatcher.Find multi-escala encontra em captura idêntica.
            Bitmap region = new Bitmap(40, 30, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(region)) {
                g.Clear(Color.FromArgb(24, 24, 24));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(200, 90, 40))) g.FillRectangle(b, 14, 10, 12, 10);
            }
            Point center; double presence; string findError;
            bool found = FoodTemplateMatcher.FindMultiScale(region, argbCal, 800, 600, out center, out presence, out findError);
            Need(found, "FindMultiScale não encontrou o template ARGB (presença " + (int)presence + "%)");
            argb.Dispose(); region.Dispose();
            Console.WriteLine("TOOLS VISION SMOKE OK: RegionChangeDetector baseline/idêntico/mudança grande/ruído/limiar/mismatch; FoodTemplateMatcher 32bpp+multi-escala."); return 0;
        } catch (Exception ex) { Console.Error.WriteLine("TOOLS VISION SMOKE FAIL: " + ex); return 1; }
    }
}
