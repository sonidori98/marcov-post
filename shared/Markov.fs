module Markov

open System
open System.Collections.Generic
open System.Text

// 文頭・文末を表すトークン(本文には現れない制御文字)
let [<Literal>] Start = "\u0002"
let [<Literal>] End = "\u0003"

let private keyOf (state: string[]) = String.Join("\u0001", state)

/// 直前 order 語 -> 次に来る語の候補(重複を残すことで出現頻度を表現する)
let buildModel order (posts: string[][]) =
    let model = Dictionary<string, ResizeArray<string>>()

    for post in posts do
        let tokens = Array.concat [ Array.create order Start; post; [| End |] ]

        for i in 0 .. tokens.Length - order - 1 do
            let key = keyOf tokens[i .. i + order - 1]

            match model.TryGetValue key with
            | true, nexts -> nexts.Add tokens[i + order]
            | _ -> model[key] <- ResizeArray [ tokens[i + order] ]

    model

/// 文末が出るか、次の語で maxLength 文字を超えるまで生成する。
/// 文と一緒に「意外さ」(選んだ語の珍しさ -log2 p の平均)も返す
let generate order maxLength (rng: Random) (model: Dictionary<string, ResizeArray<string>>) =
    let sb = StringBuilder()

    let rec loop (state: string[]) length total steps =
        let nexts = model[keyOf state]
        let next = nexts[rng.Next nexts.Count]
        let mutable same = 0

        for candidate in nexts do
            if candidate = next then
                same <- same + 1

        let total = total - Math.Log(float same / float nexts.Count, 2.0)
        let steps = steps + 1

        if next <> End && length + next.Length <= maxLength then
            sb.Append next |> ignore
            loop (Array.append state[1..] [| next |]) (length + next.Length) total steps
        else
            // 数語しかない文がたまたま高得点にならないように、分母は最低5にする
            total / float (max 5 steps)

    let surprise = loop (Array.create order Start) 0 0.0 0
    sb.ToString(), surprise
