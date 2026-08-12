using System;

namespace UOPilotNew {
    public sealed class HealRuleEvaluation {
        public readonly bool Eligible;
        public readonly string Reason;
        public HealRuleEvaluation(bool eligible,string reason){Eligible=eligible;Reason=reason??"";}
    }
    public static class HealRuleEvaluator {
        public static HealRuleEvaluation Evaluate(Rule rule,Reading hp,Reading mp,DateTime now){
            if(rule==null)return new HealRuleEvaluation(false,"regra ausente");
            if(!rule.Active)return new HealRuleEvaluation(false,"inativa");
            if(hp==null||!hp.Valid)return new HealRuleEvaluation(false,"Vida inválida");
            if(hp.Percent>rule.HpThresholdPercent)return new HealRuleEvaluation(false,"Vida acima do limite");
            if(rule.ManaMode==ManaMode.Percent){if(mp==null||!mp.Valid)return new HealRuleEvaluation(false,"Mana inválida");if(mp.Percent<rule.MinimumMana)return new HealRuleEvaluation(false,"Mana abaixo do mínimo");}
            else if(rule.ManaMode==ManaMode.Absolute){if(mp==null||mp.Number==null||!mp.Number.Valid)return new HealRuleEvaluation(false,"Mana em pontos indisponível");if(mp.Number.Current<rule.MinimumMana)return new HealRuleEvaluation(false,"Mana abaixo do mínimo");}
            if((now-rule.Last).TotalMilliseconds<rule.Cooldown)return new HealRuleEvaluation(false,"cooldown");
            return new HealRuleEvaluation(true,"elegível");
        }
    }
}
