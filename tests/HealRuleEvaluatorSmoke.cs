using System;
using UOPilotNew;
class HealRuleEvaluatorSmoke {
 static void Need(bool v,string m){if(!v)throw new Exception(m);}
 static Reading R(int p){return new Reading{Valid=true,Percent=p};}
 static int Main(){try{DateTime now=DateTime.Now;Rule r=new Rule{Active=true,HpThresholdPercent=50,Cooldown=1000,ManaMode=ManaMode.None};Need(HealRuleEvaluator.Evaluate(r,R(50),null,now).Eligible,"limite HP inclusivo");r.ManaMode=ManaMode.Percent;r.MinimumMana=30;Need(HealRuleEvaluator.Evaluate(r,R(40),R(30),now).Eligible,"percentual inclusivo");Need(!HealRuleEvaluator.Evaluate(r,R(40),R(29),now).Eligible,"mana percentual baixa");r.ManaMode=ManaMode.Absolute;r.MinimumMana=20;Need(!HealRuleEvaluator.Evaluate(r,R(40),R(90),now).Eligible,"absolute não fez fallback");Reading mp=R(1);mp.Number=new BarNumberReading{Valid=true,Current=20};Need(HealRuleEvaluator.Evaluate(r,R(40),mp,now).Eligible,"absolute inclusivo");r.Last=now;Need(!HealRuleEvaluator.Evaluate(r,R(40),mp,now).Eligible,"cooldown");Console.WriteLine("HEAL EVALUATOR SMOKE OK");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
