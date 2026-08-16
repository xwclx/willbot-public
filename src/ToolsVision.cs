using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UOPilotNew {
    // Detector puro de mudança de região. NÃO captura a tela: recebe Bitmaps e
    // arrays de luminância prontos. A captura (CopyFromScreen) fica a cargo do
    // chamador (AlarmController), o que mantém esta classe testável em isolamento.
    // O baseline é a luminância por pixel (R*30 + G*59 + B*11)/100 e a mudança é
    // a contagem de pixels cuja luminância difere do baseline por >= 32.
    public static class RegionChangeDetector {
        public const int LuminanceThreshold = 32;

        // Captura a luminância (0..255) de cada pixel de uma imagem 24bpp.
        // Imagens em outro formato são convertidas para Format24bppRgb primeiro.
        public static byte[] CaptureBaseline(Bitmap image) {
            if (image == null) return new byte[0];
            Bitmap source = image.PixelFormat == PixelFormat.Format24bppRgb ? image : To24Bpp(image);
            // Largura/altura ANTES do try: o finally descarta a cópia (quando a imagem
            // original não era 24bpp), e acessar Width/Height depois do Dispose lança
            // ArgumentException ("parâmetro inválido").
            int width = source.Width, height = source.Height;
            byte[] pixels = null;
            int stride = 0;
            BitmapData data = null;
            try {
                data = source.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                stride = data.Stride;
                pixels = new byte[Math.Abs(stride) * height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            } catch (Exception) {
                return new byte[0];
            } finally {
                if (data != null) source.UnlockBits(data);
                if (!ReferenceEquals(source, image)) source.Dispose();
            }
            byte[] luminance = new byte[width * height];
            for (int y = 0; y < height; y++) {
                int row = stride >= 0 ? y * stride : (height - 1 - y) * (-stride);
                int line = y * width;
                for (int x = 0; x < width; x++) {
                    int offset = row + x * 3;
                    byte blue = pixels[offset], green = pixels[offset + 1], red = pixels[offset + 2];
                    luminance[line + x] = (byte)((red * 30 + green * 59 + blue * 11) / 100);
                }
            }
            return luminance;
        }

        // Compara a captura atual com o baseline. thresholdPercent é a fração
        // mínima (0..100) de pixels alterados para considerar mudança
        // significativa; thresholdPercent <= 0 aceita qualquer pixel alterado.
        public static bool HasSignificantChange(Bitmap current, byte[] baseline, int width, int height, double thresholdPercent, out int changedPixels, out string error) {
            changedPixels = 0;
            error = "";
            if (current == null) { error = "captura atual ausente"; return false; }
            if (baseline == null || baseline.Length == 0) { error = "baseline ausente"; return false; }
            if (width <= 0 || height <= 0) { error = "dimensões inválidas"; return false; }
            int total = width * height;
            if (baseline.Length != total) { error = "baseline não corresponde às dimensões informadas"; return false; }
            byte[] now = CaptureBaseline(current);
            if (now.Length != total) { error = "dimensão da captura difere do baseline"; return false; }
            for (int i = 0; i < total; i++) {
                int difference = now[i] - baseline[i];
                if (difference < 0) difference = -difference;
                if (difference >= LuminanceThreshold) changedPixels++;
            }
            double percent = (double)changedPixels * 100.0 / total;
            bool significant = thresholdPercent <= 0 ? changedPixels > 0 : percent >= thresholdPercent;
            return significant;
        }

        static Bitmap To24Bpp(Bitmap image) {
            Bitmap copy = new Bitmap(image.Width, image.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(copy)) g.DrawImageUnscaled(image, 0, 0);
            return copy;
        }
    }

    // Localizador de food por template matching (edge presence), no mesmo padrão
    // do BattleListVision. Puro: recebe Bitmaps, não captura a tela. Varre a
    // região de busca procurando o template calibrado; devolve o centro em
    // coordenadas LOCAIS da região. Escala o template proporcionalmente ao
    // cliente atual (aspect ratio já validado pelo chamador).
    public static class FoodTemplateMatcher {
        // Constrói o template a partir do ROI capturado.
        public static FoodCalibration Calibrate(Bitmap template, int clientWidth, int clientHeight, out string error) {
            error = "";
            if (template == null || template.Width < 8 || template.Height < 8) { error = "template da food muito pequeno"; return null; }
            byte[] lum = RegionChangeDetector.CaptureBaseline(template);
            byte[] edge = EdgeMagnitude(lum, template.Width, template.Height);
            int edgeCount = 0; for (int i = 0; i < edge.Length; i++) if (edge[i] > 0) edgeCount++;
            if (edgeCount < 12) { error = "template pouco discriminativo (poucas bordas)"; return null; }
            return new FoodCalibration { Set = true, ReferenceWidth = clientWidth, ReferenceHeight = clientHeight,
                TemplateWidth = template.Width, TemplateHeight = template.Height,
                Luminance = lum, Edge = edge, EdgeCount = edgeCount };
        }

        // Procura o template na região. Retorna true se o melhor candidato tem
        // presença >= threshold; devolve o centro local em `center` e a presença.
        public static bool Find(Bitmap region, FoodCalibration cal, int clientWidth, int clientHeight, out Point center, out double presence, out string error) {
            center = Point.Empty; presence = 0; error = "";
            if (region == null || cal == null || !cal.Set) { error = "região/template ausente"; return false; }
            if (cal.ReferenceWidth <= 0 || cal.ReferenceHeight <= 0) { error = "referência de calibração inválida"; return false; }
            // Escala uniforme pelo cliente atual (aspect já validado).
            double scaleX = (double)clientWidth / cal.ReferenceWidth, scaleY = (double)clientHeight / cal.ReferenceHeight;
            double scale = Math.Min(scaleX, scaleY);
            if (scale <= 0.05) { error = "escala inválida"; return false; }
            int tw = Math.Max(8, (int)Math.Round(cal.TemplateWidth * scale));
            int th = Math.Max(8, (int)Math.Round(cal.TemplateHeight * scale));
            if (tw > region.Width || th > region.Height) { error = "template maior que a região de busca"; return false; }
            byte[] rl = RegionChangeDetector.CaptureBaseline(region);
            if (rl.Length != region.Width * region.Height) { error = "região ilegível"; return false; }
            // Varredura grossa depois fina.
            int step = Math.Max(1, tw / 4);
            int bestX = 0, bestY = 0; double bestPresence = -1;
            for (int y = 0; y + th <= region.Height; y += step) {
                for (int x = 0; x + tw <= region.Width; x += step) {
                    double p = PresenceAt(rl, region.Width, region.Height, x, y, tw, th, cal, scale);
                    if (p > bestPresence) { bestPresence = p; bestX = x; bestY = y; }
                }
            }
            // Refinamento local (±step) em torno do melhor grosseiro.
            int x0 = Math.Max(0, bestX - step), y0 = Math.Max(0, bestY - step);
            int x1 = Math.Min(region.Width - tw, bestX + step), y1 = Math.Min(region.Height - th, bestY + step);
            for (int y = y0; y <= y1; y++) {
                for (int x = x0; x <= x1; x++) {
                    double p = PresenceAt(rl, region.Width, region.Height, x, y, tw, th, cal, scale);
                    if (p > bestPresence) { bestPresence = p; bestX = x; bestY = y; }
                }
            }
            presence = bestPresence;
            center = new Point(bestX + tw / 2, bestY + th / 2);
            return bestPresence >= cal.IdentityThreshold;
        }

        static double PresenceAt(byte[] regionLum, int rw, int rh, int x, int y, int tw, int th, FoodCalibration cal, double scale) {
            int present = 0, expected = cal.EdgeCount;
            for (int ty = 0; ty < th && expected > 0; ty++) {
                int srcTy = (int)Math.Round(ty / scale);
                if (srcTy >= cal.TemplateHeight) srcTy = cal.TemplateHeight - 1;
                int rowTemplate = srcTy * cal.TemplateWidth;
                int rowRegion = (y + ty) * rw;
                for (int tx = 0; tx < tw; tx++) {
                    int srcTx = (int)Math.Round(tx / scale);
                    if (srcTx >= cal.TemplateWidth) srcTx = cal.TemplateWidth - 1;
                    int r = cal.Edge[rowTemplate + srcTx];
                    if (r == 0) continue;
                    int q = EdgeAt(regionLum, rw, rh, x + tx, y + ty);
                    if (q > 0) present++;
                }
            }
            if (expected == 0) return 0;
            return (double)present * 100.0 / expected;
        }

        // Variação multi-escala do Find: tenta o template em várias escalas relativas
        // ao cliente (para fotos de pasta que podem não estar no tamanho exato do
        // jogo) e retorna o melhor candidato. Escalas tentadas: 0.5, 0.75, 1.0, 1.5, 2.0.
        public static bool FindMultiScale(Bitmap region, FoodCalibration cal, int clientWidth, int clientHeight, out Point center, out double presence, out string error) {
            center = Point.Empty; presence = 0; error = "";
            if (region == null || cal == null || !cal.Set) { error = "região/template ausente"; return false; }
            if (cal.ReferenceWidth <= 0 || cal.ReferenceHeight <= 0) { error = "referência de calibração inválida"; return false; }
            double[] factors = { 0.5, 0.75, 1.0, 1.5, 2.0 };
            double best = -1; string firstError = "";
            for (int f = 0; f < factors.Length; f++) {
                // Alimenta uma cópia com a referência ajustada para a escala tentada.
                FoodCalibration scaled = cal.Copy();
                scaled.ReferenceWidth = (int)Math.Round(cal.ReferenceWidth / factors[f]);
                scaled.ReferenceHeight = (int)Math.Round(cal.ReferenceHeight / factors[f]);
                if (scaled.ReferenceWidth <= 0) scaled.ReferenceWidth = 1;
                if (scaled.ReferenceHeight <= 0) scaled.ReferenceHeight = 1;
                Point c; double p; string e;
                bool found = Find(region, scaled, clientWidth, clientHeight, out c, out p, out e);
                if (p > best) { best = p; presence = p; center = c; }
                if (found) return true;
                if (string.IsNullOrEmpty(firstError) && !string.IsNullOrEmpty(e)) firstError = e;
            }
            if (string.IsNullOrEmpty(error)) error = firstError;
            return best >= cal.IdentityThreshold;
        }

        static int EdgeAt(byte[] lum, int rw, int rh, int x, int y) {
            // Magnitude simples 3x3 (Sobel aproximado por diferenças centrais).
            if (x <= 0 || y <= 0 || x >= rw - 1 || y >= rh - 1) return 0;
            int gx = Math.Abs(lum[(y - 1) * rw + (x + 1)] + 2 * lum[y * rw + (x + 1)] + lum[(y + 1) * rw + (x + 1)]
                          - (lum[(y - 1) * rw + (x - 1)] + 2 * lum[y * rw + (x - 1)] + lum[(y + 1) * rw + (x - 1)]));
            int gy = Math.Abs(lum[(y + 1) * rw + (x - 1)] + 2 * lum[(y + 1) * rw + x] + lum[(y + 1) * rw + (x + 1)]
                          - (lum[(y - 1) * rw + (x - 1)] + 2 * lum[(y - 1) * rw + x] + lum[(y - 1) * rw + (x + 1)]));
            int mag = Math.Min(255, (gx + gy) / 4);
            return mag > 24 ? mag : 0;
        }

        // Magnitude de borda de uma imagem de luminância (mesmo kernel do EdgeAt).
        public static byte[] EdgeMagnitude(byte[] lum, int w, int h) {
            byte[] edge = new byte[w * h];
            for (int y = 0; y < h; y++) {
                for (int x = 0; x < w; x++) {
                    edge[y * w + x] = (byte)EdgeAt(lum, w, h, x, y);
                }
            }
            return edge;
        }
    }
}
