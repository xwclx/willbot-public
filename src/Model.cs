using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace UOPilotNew {
    [Flags] public enum GlobalHotkeyModifiers { None=0,Alt=1,Ctrl=2,Shift=4,Win=8 }
    public class GlobalHotkeyBinding {
        public bool Enabled;public int VirtualKey;public GlobalHotkeyModifiers Modifiers;
        public GlobalHotkeyBinding Copy(){return new GlobalHotkeyBinding{Enabled=Enabled,VirtualKey=VirtualKey,Modifiers=Modifiers};}
        public void Normalize(){Modifiers&=GlobalHotkeyModifiers.Alt|GlobalHotkeyModifiers.Ctrl|GlobalHotkeyModifiers.Shift|GlobalHotkeyModifiers.Win;if(VirtualKey<1||VirtualKey>0xFE){VirtualKey=0;Enabled=false;}}
    }
    public class GlobalHotkeySettings {
        // STOP ALL é fixo em F12 puro e tem prioridade máxima: nunca pode ser
        // editado, desativado ou roubado por outra hotkey. F-keys continuam
        // permitidas sem modificador pela regra de segurança (que bloqueia
        // apenas teclas de digitação — letras, números e espaço).
        public static GlobalHotkeyBinding FixedStopAll(){return new GlobalHotkeyBinding{Enabled=true,VirtualKey=0x7B,Modifiers=GlobalHotkeyModifiers.None};}
        public GlobalHotkeyBinding StopAll=FixedStopAll();
        public GlobalHotkeyBinding PauseExceptHeal=new GlobalHotkeyBinding();
        // Push Loot volta a ser executado pela hotkey (ferramenta como a
        // munição do Trainer): sem hotkey padrão, configurável na página Tools.
        public GlobalHotkeyBinding PushLoot=new GlobalHotkeyBinding();
        // Trava Mira: hotkey global nova da aba Tools (armar/desarmar).
        public GlobalHotkeyBinding AimLock=new GlobalHotkeyBinding();
        public void Normalize(){StopAll=FixedStopAll();if(PauseExceptHeal==null)PauseExceptHeal=new GlobalHotkeyBinding();if(PushLoot==null)PushLoot=new GlobalHotkeyBinding();if(AimLock==null)AimLock=new GlobalHotkeyBinding();StopAll.Normalize();PauseExceptHeal.Normalize();PushLoot.Normalize();AimLock.Normalize();DisableDuplicate(PauseExceptHeal,StopAll);DisableDuplicate(PushLoot,StopAll);DisableDuplicate(PushLoot,PauseExceptHeal);DisableDuplicate(AimLock,StopAll);DisableDuplicate(AimLock,PauseExceptHeal);DisableDuplicate(AimLock,PushLoot);}
        static void DisableDuplicate(GlobalHotkeyBinding lower,GlobalHotkeyBinding higher){if(lower.Enabled&&higher.Enabled&&lower.VirtualKey==higher.VirtualKey&&lower.Modifiers==higher.Modifiers)lower.Enabled=false;}
    }
    public enum InputMouseButton { Left,Right }
    public enum ManaMode { None,Percent,Absolute }
    public class Rule {
        public bool Active=true;
        // Key contains the WinForms key code and, when present, Keys modifier flags.
        public int Key=(int)System.Windows.Forms.Keys.F1;
        public int HpThresholdPercent=50;
        public ManaMode ManaMode=ManaMode.None;
        public int MinimumMana;
        // Read-only compatibility inlets for v2..v9. They are deliberately not
        // emitted by XmlSerializer after the document becomes v10.
        [XmlElement("Resource")] public string LegacyResource {get;set;}
        [XmlElement("Threshold")] public int LegacyThreshold {get;set;}
        public bool ShouldSerializeLegacyResource(){return false;}
        public bool ShouldSerializeLegacyThreshold(){return false;}
        public int Cooldown=1000;
        [XmlIgnore] public DateTime Last=DateTime.MinValue;
    }
    public class Profile {
        [XmlAttribute] public string Name="Default";
        [XmlArrayItem("Rule")] public Rule[] Rules=Settings.NewRules();
        public FishingSettings Fishing=new FishingSettings();
        public TrainerSettings Trainer=new TrainerSettings();
        public ToolsSettings Tools=new ToolsSettings();
    }
    // Calibração do template da food por visão (persistível). A aparência da food é
    // única e só o número do stack muda — o matching por PRESENÇA de borda tolera isso.
    public sealed class FoodCalibration {
        public bool Set;
        public int ReferenceWidth, ReferenceHeight;
        public int TemplateWidth, TemplateHeight;
        public byte[] Luminance = new byte[0];
        public byte[] Edge = new byte[0];
        public int EdgeCount;
        public double IdentityThreshold = 40;
        public FoodCalibration Copy() {
            return new FoodCalibration { Set = Set, ReferenceWidth = ReferenceWidth, ReferenceHeight = ReferenceHeight,
                TemplateWidth = TemplateWidth, TemplateHeight = TemplateHeight,
                Luminance = Luminance == null ? null : (byte[])Luminance.Clone(),
                Edge = Edge == null ? null : (byte[])Edge.Clone(),
                EdgeCount = EdgeCount, IdentityThreshold = IdentityThreshold };
        }
    }
    public class ToolsSettings {
        public PushLootSettings PushLoot=new PushLootSettings();
        // Eat Food All: ponto do slot da comida + intervalo de repetição.
        public NormalizedClientPoint EatFoodPoint=new NormalizedClientPoint();
        public int EatFoodIntervalMs=1000;
        public bool EatFoodEnabled;
        // Campos de visão LEGADOS (v12): mantidos apenas para desserializar configs
        // antigas com segurança; o Tools agora é só ponto+intervalo e eles são zerados
        // na normalização (nunca lidos pela UI/controller).
        public bool EatFoodUseVision;
        public NormalizedClientRectangle EatFoodSearchRegion=new NormalizedClientRectangle();
        public List<FoodCalibration> EatFoodTemplates=new List<FoodCalibration>();
        // Alarme de aparição (battle): região + sensibilidade + cooldown.
        public NormalizedClientRectangle AlarmRegion=new NormalizedClientRectangle();
        public bool AlarmEnabled;
        public int AlarmSensitivity=2;
        public int AlarmCooldownMs=2000;
        // Alarme 2 removido (decisão do usuário 2026-08-16): a função "Alarme 2
        // (janela + battle)" foi excluída. Elementos antigos desserializam com
        // segurança (XmlSerializer ignora tags desconhecidas).
        // Deslogar Char: vigia a regiao (como o Alarme) e, a cada mudanca
        // (edge-trigger via re-arm do baseline), envia em background a sequencia
        // Ctrl+L 6x + F11 + Ctrl+F11 e, opcionalmente, reloga com Enter apos o
        // intervalo. O observador permanece ativo.
        public NormalizedClientRectangle LogoutRegion=new NormalizedClientRectangle();
        public bool LogoutEnabled;
        public int LogoutSensitivity=2;
        public int LogoutCooldownMs=2000;
        public bool LogoutRelogarEnabled;
        public int LogoutRelogarIntervalMs=3000;
        // Move (aba Tools, decisão do usuário 2026-08-18): vigia a região do
        // battle como o Alarme e, a cada mudança, envia DOIS macros de tecla
        // única em sequência (tecla1 → intervalo1 → tecla2 → intervalo2).
        // Continua vigiando e re-dispara a cada mudança (estilo Alarme).
        public MoveSettings Move = new MoveSettings();
        // Walk (aba Tools, decisão do usuário 2026-08-20): loop infinito de
        // setas. Segura cada seta por HoldSeconds, solta, espera StepIntervalMs
        // e passa à próxima etapa (1..6), repetindo para sempre.
        public WalkSettings Walk = new WalkSettings();
        // Trava Mira removida (decisão do usuário 2026-08-15): AimLockItemPoint e
        // AimLockEnabled foram removidos; configs antigas desserializam com segurança.
        public void Normalize(){
            if(PushLoot==null)PushLoot=new PushLootSettings();PushLoot.Normalize();
            if(EatFoodPoint==null)EatFoodPoint=new NormalizedClientPoint();EatFoodPoint.Normalize();
            if(EatFoodIntervalMs<1)EatFoodIntervalMs=1;if(EatFoodIntervalMs>30000)EatFoodIntervalMs=30000;
            EatFoodUseVision=false;if(EatFoodSearchRegion==null)EatFoodSearchRegion=new NormalizedClientRectangle();EatFoodSearchRegion.Normalize();EatFoodSearchRegion.Set=false;
            EatFoodTemplates=new List<FoodCalibration>();
            if(AlarmRegion==null)AlarmRegion=new NormalizedClientRectangle();AlarmRegion.Normalize();
            if(AlarmSensitivity<1)AlarmSensitivity=1;if(AlarmSensitivity>10)AlarmSensitivity=10;
            if(AlarmCooldownMs<200)AlarmCooldownMs=200;if(AlarmCooldownMs>60000)AlarmCooldownMs=60000;
            if(LogoutRegion==null)LogoutRegion=new NormalizedClientRectangle();LogoutRegion.Normalize();
            if(LogoutSensitivity<1)LogoutSensitivity=1;if(LogoutSensitivity>10)LogoutSensitivity=10;
            if(LogoutCooldownMs<200)LogoutCooldownMs=200;if(LogoutCooldownMs>60000)LogoutCooldownMs=60000;
            if(LogoutRelogarIntervalMs<1)LogoutRelogarIntervalMs=1;if(LogoutRelogarIntervalMs>60000)LogoutRelogarIntervalMs=60000;
            if(Move==null)Move=new MoveSettings();Move.Normalize();
            if(Walk==null)Walk=new WalkSettings();Walk.Normalize();
        }
    }
    // Move (aba Tools): UI Enable/running flags são runtime-only (nunca vazam
    // para o XML, como em GeneralSettings). Dois macros de tecla única fixos.
    public class MoveSettings {
        public NormalizedClientRectangle Region=new NormalizedClientRectangle();
        public bool Enabled;
        public int Sensitivity=2;
        public int CooldownMs=2000;
        public string Key1Name="F1";
        public int Key1Vk=0x70;
        public int Interval1Ms=1000;
        public string Key2Name="F2";
        public int Key2Vk=0x71;
        public int Interval2Ms=1000;
        // Move 2 (Targeting): vigia uma região de battle separada; quando muda,
        // envia a tecla de ataque (espaço) repetidamente; quando volta ao
        // original, executa a sequência de move acima (tecla1 → tecla2).
        public bool TargetingEnabled;
        public NormalizedClientRectangle TargetingRegion=new NormalizedClientRectangle();
        public string TargetingAttackKeyName="Space";
        public int TargetingAttackKeyVk=0x20;
        public int TargetingAttackIntervalMs=400;
        public int TargetingMoveIntervalMs=2000;
        public void Normalize(){
            if(Region==null)Region=new NormalizedClientRectangle();Region.Normalize();
            if(TargetingRegion==null)TargetingRegion=new NormalizedClientRectangle();TargetingRegion.Normalize();
            if(Sensitivity<1)Sensitivity=1;if(Sensitivity>10)Sensitivity=10;
            if(CooldownMs<200)CooldownMs=200;if(CooldownMs>60000)CooldownMs=60000;
            if(Key1Name==null)Key1Name="";Key1Name=Key1Name.Trim();if(Key1Name.Length==0)Key1Name="F1";
            if(Key1Vk<0x08)Key1Vk=0x08;if(Key1Vk>0xFE)Key1Vk=0xFE;
            if(Key2Name==null)Key2Name="";Key2Name=Key2Name.Trim();if(Key2Name.Length==0)Key2Name="F2";
            if(Key2Vk<0x08)Key2Vk=0x08;if(Key2Vk>0xFE)Key2Vk=0xFE;
            if(Interval1Ms<1)Interval1Ms=1;if(Interval1Ms>60000)Interval1Ms=60000;
            if(Interval2Ms<1)Interval2Ms=1;if(Interval2Ms>60000)Interval2Ms=60000;
            if(TargetingAttackKeyName==null)TargetingAttackKeyName="";TargetingAttackKeyName=TargetingAttackKeyName.Trim();if(TargetingAttackKeyName.Length==0)TargetingAttackKeyName="Space";
            if(TargetingAttackKeyVk<0x08)TargetingAttackKeyVk=0x08;if(TargetingAttackKeyVk>0xFE)TargetingAttackKeyVk=0xFE;
            if(TargetingAttackIntervalMs<50)TargetingAttackIntervalMs=50;if(TargetingAttackIntervalMs>60000)TargetingAttackIntervalMs=60000;
            if(TargetingMoveIntervalMs<100)TargetingMoveIntervalMs=100;if(TargetingMoveIntervalMs>60000)TargetingMoveIntervalMs=60000;
        }
    }
    // Walk (aba Tools): loop infinito de setas (etapas 1..6). Cada etapa segura
    // a seta por HoldSeconds, solta, espera StepIntervalMs e passa à próxima.
    public class WalkStep {
        public bool Enabled;
        public string KeyName="Up";
        public int KeyVk=0x26;
        public int HoldSeconds=1;
        public void Normalize(){
            if(KeyName==null)KeyName="";KeyName=KeyName.Trim();
            if(KeyVk!=0x25&&KeyVk!=0x26&&KeyVk!=0x27&&KeyVk!=0x28){KeyVk=0x26;KeyName="Up";}
            if(KeyName.Length==0)KeyName=ArrowName(KeyVk);
            if(HoldSeconds<1)HoldSeconds=1;if(HoldSeconds>600)HoldSeconds=600;
        }
        static string ArrowName(int vk){return vk==0x25?"Left":vk==0x26?"Up":vk==0x27?"Right":"Down";}
    }
    public class WalkSettings {
        public bool Enabled;
        public WalkStep[] Steps;
        public int StepIntervalMs=1000;
        public WalkSettings(){Steps=new WalkStep[6];for(int i=0;i<6;i++)Steps[i]=new WalkStep();}
        public void Normalize(){
            WalkStep[] source=Steps;
            WalkStep[] normalized=new WalkStep[6];
            int count=0;
            if(source!=null)for(int i=0;i<source.Length&&count<6;i++)if(source[i]!=null)normalized[count++]=source[i];
            while(count<6)normalized[count++]=new WalkStep();
            Steps=normalized;
            for(int i=0;i<6;i++)Steps[i].Normalize();
            if(StepIntervalMs<1)StepIntervalMs=1;if(StepIntervalMs>60000)StepIntervalMs=60000;
        }
    }
    public class PushLootSettings {
        public bool Enabled;
        public NormalizedClientPoint Destination=new NormalizedClientPoint();
        public int HoldMilliseconds=250;
        public void Normalize(){if(Destination==null)Destination=new NormalizedClientPoint();Destination.Normalize();if(HoldMilliseconds<1)HoldMilliseconds=1;if(HoldMilliseconds>2000)HoldMilliseconds=2000;}
    }
    // Only calibration belongs to the profile. UI Enable/running flags are
    // intentionally absent so they can never leak into the XML.
    public class TrainerSettings {
        public NormalizedClientPoint MotherSlimePoint=new NormalizedClientPoint();
        public NormalizedClientPoint SlimeAttackPoint=new NormalizedClientPoint();
        public int SlimeIntervalMs=1000;
        public InputMouseButton SlimeMouseButton=InputMouseButton.Right;
        public NormalizedClientRectangle BattleListRegion=new NormalizedClientRectangle();
        public NormalizedClientPoint AmmoSource=new NormalizedClientPoint();
        public NormalizedClientPoint AmmoDestination=new NormalizedClientPoint();
        [XmlElement("GoldSearchRegion")] public NormalizedClientRectangle LegacyGoldSearchRegion {get;set;}
        [XmlElement("GoldDestination")] public NormalizedClientPoint LegacyGoldDestination {get;set;}
        public bool ShouldSerializeLegacyGoldSearchRegion(){return false;}
        public bool ShouldSerializeLegacyGoldDestination(){return false;}
        [XmlIgnore] public NormalizedClientRectangle GoldSearchRegion {get{return LegacyGoldSearchRegion??new NormalizedClientRectangle();}set{LegacyGoldSearchRegion=value;}}
        [XmlIgnore] public NormalizedClientPoint GoldDestination {get{return LegacyGoldDestination??new NormalizedClientPoint();}set{LegacyGoldDestination=value;}}
        public int AmmoHoldMilliseconds=250;
        public bool AmmoConfirmQuantityWithEnter;
        public MonkCalibration MonkCalibration=new MonkCalibration();
        public int MonkStopHp=30;
        public int MonkResumeHp=80;
        public void Normalize(){
            if(MotherSlimePoint==null)MotherSlimePoint=new NormalizedClientPoint();
            if(SlimeAttackPoint==null)SlimeAttackPoint=new NormalizedClientPoint();
            if(BattleListRegion==null)BattleListRegion=new NormalizedClientRectangle();
            if(AmmoSource==null)AmmoSource=new NormalizedClientPoint();
            if(AmmoDestination==null)AmmoDestination=new NormalizedClientPoint();
            if(MonkCalibration==null)MonkCalibration=new MonkCalibration();
            MotherSlimePoint.Normalize();SlimeAttackPoint.Normalize();
            if(SlimeIntervalMs<300)SlimeIntervalMs=300;if(SlimeIntervalMs>10000)SlimeIntervalMs=10000;
            if(SlimeMouseButton!=InputMouseButton.Left&&SlimeMouseButton!=InputMouseButton.Right)SlimeMouseButton=InputMouseButton.Right;
            BattleListRegion.RequiresSelection=false;BattleListRegion.Normalize();
            AmmoSource.Normalize();AmmoDestination.Normalize();
            if(AmmoHoldMilliseconds<100)AmmoHoldMilliseconds=100;if(AmmoHoldMilliseconds>1000)AmmoHoldMilliseconds=1000;
            MonkCalibration.Normalize();
            if(MonkStopHp<0)MonkStopHp=0;if(MonkStopHp>95)MonkStopHp=95;
            if(MonkResumeHp<5)MonkResumeHp=5;if(MonkResumeHp>100)MonkResumeHp=100;
            if(MonkResumeHp-MonkStopHp<5){MonkResumeHp=Math.Min(100,MonkStopHp+5);if(MonkResumeHp-MonkStopHp<5)MonkStopHp=MonkResumeHp-5;}
        }
    }
    public class MonkCalibration {
        public bool Set;
        public int ReferenceClientWidth,ReferenceClientHeight,ReferenceRoiWidth,ReferenceRoiHeight;
        public int RowHeight=25,RowPitch=25,FirstRowTop;
        public int HpX=28,HpY=18,HpWidth=127,HpHeight=5;
        public byte[] Fingerprint=new byte[0],EdgeFingerprint=new byte[0],FingerprintMask=new byte[0];
        public int FingerprintWidth=32,FingerprintHeight=16,IdentityThreshold=78,CalibrationConfidence,InformativePixels;
        public double EdgeVariance;
        // TargetRow is 1-based (1 = first row of the Battle List) and identifies
        // which row was captured/calibrated. TargetName is an optional label used
        // only for display/persistence; it never participates in matching.
        public int TargetRow=1;
        public string TargetName="";
        public string ExpectedLabel="Alvo",ConfidenceMetadata="";
        public MonkCalibration Copy(){return new MonkCalibration{Set=Set,ReferenceClientWidth=ReferenceClientWidth,ReferenceClientHeight=ReferenceClientHeight,ReferenceRoiWidth=ReferenceRoiWidth,ReferenceRoiHeight=ReferenceRoiHeight,RowHeight=RowHeight,RowPitch=RowPitch,FirstRowTop=FirstRowTop,HpX=HpX,HpY=HpY,HpWidth=HpWidth,HpHeight=HpHeight,Fingerprint=Fingerprint==null?new byte[0]:(byte[])Fingerprint.Clone(),EdgeFingerprint=EdgeFingerprint==null?new byte[0]:(byte[])EdgeFingerprint.Clone(),FingerprintMask=FingerprintMask==null?new byte[0]:(byte[])FingerprintMask.Clone(),FingerprintWidth=FingerprintWidth,FingerprintHeight=FingerprintHeight,IdentityThreshold=IdentityThreshold,CalibrationConfidence=CalibrationConfidence,InformativePixels=InformativePixels,EdgeVariance=EdgeVariance,TargetRow=TargetRow,TargetName=TargetName,ExpectedLabel=ExpectedLabel,ConfidenceMetadata=ConfidenceMetadata};}
        public void Normalize(){
            if(Fingerprint==null)Fingerprint=new byte[0];if(EdgeFingerprint==null)EdgeFingerprint=new byte[0];if(FingerprintMask==null)FingerprintMask=new byte[0];
            if(TargetName==null)TargetName="";TargetName=TargetName.Trim();
            if(TargetRow<1||TargetRow>64)TargetRow=1;
            if(string.IsNullOrWhiteSpace(ExpectedLabel)||string.Equals(ExpectedLabel,"Training Dummy",StringComparison.OrdinalIgnoreCase))ExpectedLabel=TargetName.Length>0?TargetName:"Alvo";
            if(RowHeight<16||RowHeight>60)RowHeight=25;if(RowPitch<RowHeight||RowPitch>80)RowPitch=RowHeight;
            if(FirstRowTop<0)FirstRowTop=0;if(HpX<0)HpX=0;if(HpY<0)HpY=0;if(HpWidth<8)HpWidth=127;if(HpHeight<2||HpHeight>12)HpHeight=5;
            if(FingerprintWidth<8||FingerprintWidth>64)FingerprintWidth=32;if(FingerprintHeight<6||FingerprintHeight>32)FingerprintHeight=16;
            if(IdentityThreshold<65||IdentityThreshold>95)IdentityThreshold=78;
            int count=FingerprintWidth*FingerprintHeight;
            if(EdgeFingerprint.Length==0&&Fingerprint.Length==count&&count>0)EdgeFingerprint=(byte[])Fingerprint.Clone();
            // InformativePixels/EdgeVariance never survive from the XML: always
            // recalculate from the actual signature arrays (FingerprintMask and
            // EdgeFingerprint). Lengths, mask values and real variance are the only
            // source of truth; any inconsistency clears the template.
            if(count<=0||EdgeFingerprint.Length!=count||FingerprintMask.Length!=count||(Fingerprint.Length!=0&&Fingerprint.Length!=count)){
                Set=false;Fingerprint=new byte[0];EdgeFingerprint=new byte[0];FingerprintMask=new byte[0];InformativePixels=0;EdgeVariance=0;return;
            }
            long sum=0,sum2=0;int informative=0;
            for(int i=0;i<count;i++){
                byte m=FingerprintMask[i];
                if(m!=0&&m!=255){Set=false;Fingerprint=new byte[0];EdgeFingerprint=new byte[0];FingerprintMask=new byte[0];InformativePixels=0;EdgeVariance=0;return;}
                if(m!=0){informative++;int e=EdgeFingerprint[i];sum+=e;sum2+=e*e;}
            }
            double variance=informative==0?0:sum2/(double)informative-Math.Pow(sum/(double)informative,2);
            InformativePixels=informative;EdgeVariance=variance;
            bool ok=Set&&ReferenceClientWidth>0&&ReferenceClientHeight>0&&ReferenceRoiWidth>=40&&ReferenceRoiHeight>=RowHeight&&informative>=16&&variance>=12;
            if(!ok){Set=false;Fingerprint=new byte[0];EdgeFingerprint=new byte[0];FingerprintMask=new byte[0];InformativePixels=0;EdgeVariance=0;}
        }
    }
    // A position in the client area. Reference dimensions preserve the aspect
    // ratio for which the position was calibrated.
    public class NormalizedClientPoint {
        public bool Set;
        public float X,Y;
        public int ReferenceWidth,ReferenceHeight;
        public NormalizedClientPoint Copy(){return new NormalizedClientPoint{Set=Set,X=X,Y=Y,ReferenceWidth=ReferenceWidth,ReferenceHeight=ReferenceHeight};}
        public void Normalize(){
            if(float.IsNaN(X)||float.IsInfinity(X)||float.IsNaN(Y)||float.IsInfinity(Y)){X=0;Y=0;Set=false;}
            if(X<0)X=0;if(X>1)X=1;if(Y<0)Y=0;if(Y>1)Y=1;
            if(ReferenceWidth<=0||ReferenceHeight<=0)Set=false;
        }
    }
    // Rectangle expressed as fractions of the client area.  Unlike runtime
    // Enable/running state, this calibration belongs to a profile.
    public class NormalizedClientRectangle {
        public bool Set;
        public float X,Y,W,H;
        public int ReferenceWidth,ReferenceHeight;
        // True only for a conservatively converted v2 Water point.  Such an
        // area is shown to the user, but is deliberately not executable.
        public bool RequiresSelection;
        public NormalizedClientRectangle Copy(){return new NormalizedClientRectangle{Set=Set,X=X,Y=Y,W=W,H=H,ReferenceWidth=ReferenceWidth,ReferenceHeight=ReferenceHeight,RequiresSelection=RequiresSelection};}
        public void Normalize(){
            if(float.IsNaN(X)||float.IsInfinity(X)||float.IsNaN(Y)||float.IsInfinity(Y)||float.IsNaN(W)||float.IsInfinity(W)||float.IsNaN(H)||float.IsInfinity(H)){X=Y=W=H=0;Set=false;RequiresSelection=false;}
            if(X<0)X=0;if(X>1)X=1;if(Y<0)Y=0;if(Y>1)Y=1;
            if(W<0)W=0;if(H<0)H=0;if(W>1-X)W=1-X;if(H>1-Y)H=1-Y;
            if(ReferenceWidth<=0||ReferenceHeight<=0||W<=0||H<=0)Set=false;
        }
    }
    public class FishingSettings {
        public NormalizedClientPoint Rod=new NormalizedClientPoint();
        public NormalizedClientRectangle WaterArea=new NormalizedClientRectangle();
        // Read-only compatibility inlet for the v2 <Water> point. XmlSerializer
        // never writes it again, so a successful load permanently removes it.
        [XmlElement("Water")] public NormalizedClientPoint LegacyWater {get;set;}
        public bool ShouldSerializeLegacyWater(){return false;}
        public int RodToWaterDelayMs=500,CycleIntervalMs=2000,CycleLimit;
        // Eat Fish LEGADO (v12): mantido apenas para desserializar configs antigas com segurança;
        // o recurso foi removido e os campos são zerados na normalização (nunca lidos pela UI/controller).
        public bool EatFishEnabled;
        public string EatFishFolder="";
        public List<FoodCalibration> EatFishTemplates=new List<FoodCalibration>();
        public NormalizedClientRectangle EatFishSearchRegion=new NormalizedClientRectangle();
        public void Normalize(){
            if(Rod==null)Rod=new NormalizedClientPoint();if(WaterArea==null)WaterArea=new NormalizedClientRectangle();
            Rod.Normalize();
            if(LegacyWater!=null){LegacyWater.Normalize();if(LegacyWater.Set&&!WaterArea.Set){float w=1f/LegacyWater.ReferenceWidth,h=1f/LegacyWater.ReferenceHeight;float x=LegacyWater.X-w/2,y=LegacyWater.Y-h/2;if(x<0)x=0;if(y<0)y=0;if(x+w>1)x=1-w;if(y+h>1)y=1-h;WaterArea=new NormalizedClientRectangle{Set=true,X=x,Y=y,W=w,H=h,ReferenceWidth=LegacyWater.ReferenceWidth,ReferenceHeight=LegacyWater.ReferenceHeight,RequiresSelection=true};}LegacyWater=null;}
            WaterArea.Normalize();
            if(RodToWaterDelayMs<100)RodToWaterDelayMs=100;if(RodToWaterDelayMs>60000)RodToWaterDelayMs=60000;
            if(CycleIntervalMs<250)CycleIntervalMs=250;if(CycleIntervalMs>60000)CycleIntervalMs=60000;
            if(CycleLimit<0)CycleLimit=0;if(CycleLimit>100000)CycleLimit=100000;
            EatFishEnabled=false;EatFishFolder="";EatFishTemplates=new List<FoodCalibration>();
            if(EatFishSearchRegion==null)EatFishSearchRegion=new NormalizedClientRectangle();EatFishSearchRegion.Normalize();EatFishSearchRegion.Set=false;
        }
    }
    // X/Y/W/H are always fractions of the client area and identify the bar interior, not its fill.
    public class Bar {
        public bool Set, ColorValid;
        public float X,Y,W,H;
        public int R,G,B;
        public int Tolerance=70, Confidence;
        public bool AutoDetected;
        public string Kind="", ColorClass="";
        public int GeometryVersion=2;
        public string Origin="";
        public bool GeometryValid;
        public int ValidationWidth, ValidationHeight;
        public string ValidationNote="";
    }
    public class GeneralMacro {
        [XmlIgnore] public bool Enabled;
        public string KeyName;
        public int KeyVk;
        public int IntervalMs;
        // Compatibility inlet only. General is always posted to the attached
        // window in v10, regardless of this old value.
        [XmlElement("Background")] public bool LegacyBackground {get;set;}
        public bool ShouldSerializeLegacyBackground(){return false;}
    }
    // Global macros; intentionally not per profile. UI Enable/running flags stay
    // runtime-only so they never leak into the XML.
    public class GeneralSettings {
        public GeneralMacro[] Macros;
        public GeneralSettings(){Macros=new GeneralMacro[4];for(int i=0;i<4;i++)Macros[i]=new GeneralMacro{Enabled=false,KeyName="F1",KeyVk=0x70,IntervalMs=1000};}
        public void Normalize(){
            GeneralMacro[] source=Macros;
            GeneralMacro[] normalized=new GeneralMacro[4];
            int count=0;
            if(source!=null)for(int i=0;i<source.Length&&count<4;i++)if(source[i]!=null)normalized[count++]=source[i];
            while(count<4)normalized[count++]=new GeneralMacro{KeyName="F1",KeyVk=0x70,IntervalMs=1000};
            Macros=normalized;
            for(int i=0;i<4;i++){
                GeneralMacro m=Macros[i];
                m.Enabled=false;
                if(m.KeyName==null)m.KeyName="";
                m.KeyName=m.KeyName.Trim();
                if(m.KeyName.Length==0)m.KeyName="F1";
                if(m.KeyVk<0x08)m.KeyVk=0x08;
                if(m.KeyVk>0xFE)m.KeyVk=0xFE;
                if(m.IntervalMs<1)m.IntervalMs=1;
                if(m.IntervalMs>60000)m.IntervalMs=60000;
            }
        }
    }
    [XmlRoot("Settings")]
    public class Settings {
        [XmlAttribute] public int Version=12;
        public bool AlwaysOnTop=true;
        public string TargetTitle="";
        public uint TargetPid;
        public int CalibWidth, CalibHeight;
        public Bar HP=new Bar(), MP=new Bar();
        [XmlArrayItem("Profile")] public List<Profile> Profiles=new List<Profile>();
        public GeneralSettings General;
        public GlobalHotkeySettings GlobalHotkeys;
        public Settings(){General=new GeneralSettings();GlobalHotkeys=new GlobalHotkeySettings();}
        public static Rule[] NewRules(){Rule[] r=new Rule[3];for(int i=0;i<3;i++)r[i]=new Rule();return r;}
        public Profile FindProfile(string name){for(int i=0;i<Profiles.Count;i++)if(string.Equals(Profiles[i].Name,name,StringComparison.OrdinalIgnoreCase))return Profiles[i];return null;}
        public static Profile CreateDefaultProfile(string name){Profile p=new Profile();p.Name=string.IsNullOrWhiteSpace(name)?"Default":name.Trim();NormalizeProfile(p);return p;}
        public Profile GetOrCreateProfile(string name,out bool created){Profile p=FindProfile(name);created=p==null;if(p==null){p=CreateDefaultProfile(name);Profiles.Add(p);}NormalizeProfile(p);return p;}
        // Remove um perfil por nome (ignora caixa). Nunca remove o último perfil:
        // a lista deve sempre manter ao menos 1 perfil. Retorna false quando o
        // perfil não existe ou quando ele seria o único restante.
        public bool RemoveProfile(string name){
            if(Profiles==null)return false;
            Profile found=null;
            for(int i=0;i<Profiles.Count;i++)if(Profiles[i]!=null&&string.Equals(Profiles[i].Name,name,StringComparison.OrdinalIgnoreCase)){found=Profiles[i];break;}
            if(found==null)return false;
            if(Profiles.Count<=1)return false;
            Profiles.Remove(found);
            return true;
        }
        public void Normalize(){bool disabledMp;NormalizeFromVersion(12,out disabledMp);}
        // Returns whether the persistent representation changed. Runtime-only
        // fields are intentionally excluded by XmlSerializer from this check.
        public bool NormalizeFromVersion(int sourceVersion){bool disabledMp;return NormalizeFromVersion(sourceVersion,out disabledMp);}
        public bool NormalizeFromVersion(int sourceVersion,out bool disabledMp){string before=PersistentSnapshot(this);disabledMp=false;if(Profiles==null)Profiles=new List<Profile>();for(int i=Profiles.Count-1;i>=0;i--){if(Profiles[i]==null){Profiles.RemoveAt(i);continue;}if(string.IsNullOrWhiteSpace(Profiles[i].Name))Profiles[i].Name="Default";disabledMp|=NormalizeProfile(Profiles[i],sourceVersion);}if(HP==null)HP=new Bar();if(MP==null)MP=new Bar();if(General==null)General=new GeneralSettings();General.Normalize();if(GlobalHotkeys==null)GlobalHotkeys=new GlobalHotkeySettings();GlobalHotkeys.Normalize();Version=12;return !string.Equals(before,PersistentSnapshot(this),StringComparison.Ordinal);}
        static string PersistentSnapshot(Settings s){XmlSerializer ser=new XmlSerializer(typeof(Settings));System.Text.StringBuilder text=new System.Text.StringBuilder();XmlWriterSettings options=new XmlWriterSettings();options.OmitXmlDeclaration=true;options.Indent=false;using(XmlWriter writer=XmlWriter.Create(text,options))ser.Serialize(writer,s);return text.ToString();}
        public static void NormalizeProfile(Profile p){NormalizeProfile(p,12);}
        static bool NormalizeProfile(Profile p,int sourceVersion){bool disabledMp=false;Rule[] source=p.Rules;Rule[] normalized=NewRules();if(source!=null)for(int i=0;i<3&&i<source.Length;i++)if(source[i]!=null){bool disabled;normalized[i]=NormalizeRule(source[i],sourceVersion,out disabled);disabledMp|=disabled;}p.Rules=normalized;if(p.Fishing==null)p.Fishing=new FishingSettings();p.Fishing.Normalize();if(p.Trainer==null)p.Trainer=new TrainerSettings();if(p.Tools==null)p.Tools=new ToolsSettings();p.Tools.Normalize();if(sourceVersion<11)p.Tools.PushLoot.Enabled=false;if(p.Trainer.LegacyGoldDestination!=null){p.Trainer.LegacyGoldDestination.Normalize();if(!p.Tools.PushLoot.Destination.Set&&p.Trainer.LegacyGoldDestination.Set)p.Tools.PushLoot.Destination=p.Trainer.LegacyGoldDestination.Copy();}p.Trainer.LegacyGoldDestination=null;p.Trainer.LegacyGoldSearchRegion=null;p.Trainer.Normalize();p.Tools.Normalize();return disabledMp;}
        static Rule NormalizeRule(Rule r,int sourceVersion,out bool disabledMp){disabledMp=false;if(sourceVersion<=9){if(string.Equals(r.LegacyResource,"MP",StringComparison.OrdinalIgnoreCase)){r.Active=false;disabledMp=true;}else if(r.LegacyResource!=null)r.HpThresholdPercent=r.LegacyThreshold;r.ManaMode=ManaMode.None;r.MinimumMana=0;}if(r.HpThresholdPercent<0)r.HpThresholdPercent=0;if(r.HpThresholdPercent>100)r.HpThresholdPercent=100;if(r.ManaMode!=ManaMode.None&&r.ManaMode!=ManaMode.Percent&&r.ManaMode!=ManaMode.Absolute)r.ManaMode=ManaMode.None;if(r.MinimumMana<0)r.MinimumMana=0;if(r.ManaMode==ManaMode.Percent&&r.MinimumMana>100)r.MinimumMana=100;if(r.ManaMode==ManaMode.Absolute&&r.MinimumMana>100000)r.MinimumMana=100000;if(r.Cooldown<100)r.Cooldown=100;if(r.Cooldown>60000)r.Cooldown=60000;if((r.Key&0xFFFF)==0)r.Key=(int)System.Windows.Forms.Keys.F1;r.LegacyResource=null;r.LegacyThreshold=0;r.Last=DateTime.MinValue;return r;}
    }
    // Only used to read the unversioned, single-profile format.
    [XmlRoot("Settings")]
    public class LegacySettings {
        public string TargetTitle=""; public uint TargetPid; public int CalibWidth,CalibHeight;
        public Bar HP=new Bar(),MP=new Bar(); [XmlArrayItem("Rule")] public LegacyRule[] Rules;
    }
    public class LegacyRule { public bool Active=true; public int Key=(int)System.Windows.Forms.Keys.F1; public int Modifiers; public string Resource="HP"; public int Threshold=50; public int Cooldown=1000; }
    static class Store {
        static string PathName { get { string d=Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","runtime"));if(!Directory.Exists(d))Directory.CreateDirectory(d);return Path.Combine(d,"willbot.xml");} }
        public static Settings Load(out string notice){return LoadFrom(PathName,out notice,true);}
        public static Settings LoadFrom(string path,out string notice,bool backupLegacy){
            notice="";if(!File.Exists(path))return new Settings();
            try {
                string foundVersion;using(XmlReader xr=XmlReader.Create(path)){xr.MoveToContent();foundVersion=xr.GetAttribute("Version");}
                 if(foundVersion=="2"||foundVersion=="3"||foundVersion=="4"||foundVersion=="5"||foundVersion=="6"||foundVersion=="7"||foundVersion=="8"||foundVersion=="9"||foundVersion=="10"||foundVersion=="11"||foundVersion=="12"){int version=int.Parse(foundVersion);bool legacyElements=HasRemovableLegacyElements(path);Settings s;using(FileStream f=File.OpenRead(path))s=(Settings)new XmlSerializer(typeof(Settings)).Deserialize(f);bool disabledMp;bool normalized=s.NormalizeFromVersion(version,out disabledMp);if(version!=12||legacyElements||normalized){string saveError;if(version!=12&&backupLegacy)File.Copy(path,path+".legacy.bak",true);if(!SaveTo(s,path,out saveError))notice="XML carregado, mas a normalização não pôde ser salva: "+saveError;else if(version!=12)notice="Configuração migrada para v12; backup .legacy.bak criado."+(disabledMp?" Regra MP antiga desativada por segurança.":"");else notice="Configuração v12 sanitizada e salva.";}return s;}
                LegacySettings old;using(FileStream f=File.OpenRead(path))old=(LegacySettings)new XmlSerializer(typeof(LegacySettings)).Deserialize(f);
                Settings migrated=new Settings();migrated.TargetTitle=old.TargetTitle;migrated.TargetPid=old.TargetPid;migrated.CalibWidth=old.CalibWidth;migrated.CalibHeight=old.CalibHeight;migrated.HP=old.HP??new Bar();migrated.MP=old.MP??new Bar();
                string name=ProfileNames.FromTitle(old.TargetTitle);if(name==null)name="Default";bool created;Profile p=migrated.GetOrCreateProfile(name,out created);
                bool oldMp=false;if(old.Rules!=null)for(int i=0;i<3&&i<old.Rules.Length;i++){LegacyRule x=old.Rules[i];if(x==null)continue;p.Rules[i].Active=x.Active;p.Rules[i].Key=x.Key|LegacyModifierFlags(x.Modifiers);p.Rules[i].HpThresholdPercent=x.Threshold;p.Rules[i].ManaMode=ManaMode.None;p.Rules[i].Cooldown=x.Cooldown;if(string.Equals(x.Resource,"MP",StringComparison.OrdinalIgnoreCase)){p.Rules[i].Active=false;oldMp=true;}}
                migrated.Normalize();string error;if(backupLegacy){string backup=path+".legacy.bak";File.Copy(path,backup,true);}if(!SaveTo(migrated,path,out error))notice="XML legado carregado, mas migração não pôde ser salva: "+error;else notice="XML legado migrado para o perfil "+name+"; backup .legacy.bak criado."+(oldMp?" Regra MP antiga desativada por segurança.":"");return migrated;
            } catch(Exception ex){notice="Configuração inválida ignorada: "+ex.Message;return new Settings();}
        }
        static bool HasRemovableLegacyElements(string path){
            string[] parents=new string[64];
            using(XmlReader reader=XmlReader.Create(path))while(reader.Read())if(reader.NodeType==XmlNodeType.Element){string name=reader.LocalName,parent=reader.Depth>0?parents[reader.Depth-1]:"";if(name=="GoldSearchRegion"||name=="GoldDestination"||(parent=="Rule"&&(name=="Resource"||name=="Threshold"))||(parent=="GeneralMacro"&&(name=="Background"||name=="Enabled"))||(parent=="Trainer"&&(name=="Enable"||name=="Enabled"||name=="Running"))||(parent=="Fishing"&&(name=="Water"||name=="CapacityRegion"||name=="UseCapacityLimit"||name=="CapacityThreshold")))return true;if(reader.Depth<parents.Length)parents[reader.Depth]=name;}
            return false;
        }
        static int LegacyModifierFlags(int m){int x=0;if((m&1)!=0)x|=(int)System.Windows.Forms.Keys.Control;if((m&2)!=0)x|=(int)System.Windows.Forms.Keys.Alt;if((m&4)!=0)x|=(int)System.Windows.Forms.Keys.Shift;return x;}
        public static bool Save(Settings s,out string error){return SaveTo(s,PathName,out error);}
        public static bool SaveTo(Settings s,string path,out string error){
            string temp=path+".tmp";bool[] enabled=null;
            try{
                if(s!=null&&s.General!=null&&s.General.Macros!=null){enabled=new bool[s.General.Macros.Length];for(int i=0;i<enabled.Length;i++)enabled[i]=s.General.Macros[i]!=null&&s.General.Macros[i].Enabled;}
                s.Normalize();string dir=Path.GetDirectoryName(Path.GetFullPath(path));if(!Directory.Exists(dir))Directory.CreateDirectory(dir);XmlSerializer ser=new XmlSerializer(typeof(Settings));XmlWriterSettings xs=new XmlWriterSettings();xs.Indent=true;xs.Encoding=new System.Text.UTF8Encoding(false);using(XmlWriter w=XmlWriter.Create(temp,xs))ser.Serialize(w,s);if(File.Exists(path))File.Replace(temp,path,path+".bak",true);else File.Move(temp,path);error="";return true;
            }catch(Exception ex){try{if(File.Exists(temp))File.Delete(temp);}catch{}error=ex.Message;return false;}
            finally{if(enabled!=null&&s!=null&&s.General!=null&&s.General.Macros!=null)for(int i=0;i<enabled.Length&&i<s.General.Macros.Length;i++)if(s.General.Macros[i]!=null)s.General.Macros[i].Enabled=enabled[i];}
        }
    }
    static class ProfileNames {
        public static string FromTitle(string title){if(title==null)return null;System.Text.RegularExpressions.Match m=System.Text.RegularExpressions.Regex.Match(title,@"^\s*DeusOLD\s*-\s*(.*?)\s*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);if(!m.Success)return null;string n=m.Groups[1].Value.Trim();return n.Length==0?null:n;}
    }
    public class Reading { public bool Valid; public int Percent; public int EmptyWidth, UsableWidth, Confidence; public string Error, ColorClass; public BarNumberReading Number; }
    public class BarNumberReading { public bool Valid; public int Current,Maximum,Confidence; public string Error="número indisponível"; }
}
