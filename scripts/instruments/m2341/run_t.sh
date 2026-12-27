#!/usr/bin/env bash
# (2341) 線の前半が回すクラス。使い方：run_t.sh <木> [クラス…]（既定＝足した・書き換えたクラス）
T="${1:?木}"; shift; C=("$@"); [ ${#C[@]} -eq 0 ] && C=(PressReachTests PressReachInstrumentTests OpeningConsciousnessTests PoliticsStepFusionTests DerivedValueRatchetTests FactoryIdeologyInstrumentTests RetiredNameRosterTests AdminServesRuleTests NationalIdeologyWeight RuleSharesFormTests)
F=""; for c in "${C[@]}"; do F="${F:+$F|}FullyQualifiedName~$c"; done
dotnet test "$T/PriceOfBread.Tests" -c Release --filter "$F"
