open System
open System.Collections.Generic
open Browser.Dom
open Browser.Types
open Fable.Core

[<Emit("fetch($0).then(r => { if (!r.ok) throw new Error('HTTP ' + r.status); return r.json(); }).then($1).catch($2)")>]
let loadJson (url: string) (onOk: string[][] -> unit) (onError: obj -> unit) : unit = jsNative

[<Emit("navigator.clipboard.writeText($0).then($1)")>]
let copyText (text: string) (onDone: unit -> unit) : unit = jsNative

let element id = document.getElementById id
let button = element "generate" :?> HTMLButtonElement
let results = element "results"
let status = element "status"

let [<Literal>] HistorySize = 20

/// 入力欄の値を範囲内の整数にして、欄の表示もそろえる
let readNumber id fallback minimum maximum =
    let input = element id :?> HTMLInputElement

    let value =
        match Int32.TryParse input.value with
        | true, v -> min maximum (max minimum v)
        | _ -> fallback

    input.value <- string value
    value

/// 新しい文を一番上に積む
let addCard (text: string) =
    let card = document.createElement "li"
    let body = document.createElement "p"
    // 本文は textContent で入れる(HTMLとして解釈させない)
    body.textContent <- text
    let copy = document.createElement "button" :?> HTMLButtonElement
    copy.className <- "copy"
    copy.textContent <- "コピー"
    copy.onclick <- fun _ -> copyText text (fun () -> copy.textContent <- "コピーした")
    card.appendChild body |> ignore
    card.appendChild copy |> ignore
    results.insertBefore (card, results.firstChild) |> ignore

    if results.children.length > HistorySize then
        results.removeChild results.lastChild |> ignore

let start (posts: string[][]) =
    let originals = HashSet<string>(posts |> Array.map (String.concat ""))
    // 参照する語数ごとのモデルは、初めて使うときに作る
    let models = Dictionary<int, Dictionary<string, ResizeArray<string>>>()
    let shown = HashSet<string>()
    let rng = Random()

    /// 原文の丸写しと表示済みの文を避けて1件作る
    let rec next order maxLength tries =
        let text = Markov.generate order maxLength rng models[order]

        if text <> "" && not (originals.Contains text) && shown.Add text then Some text
        elif tries > 1 then next order maxLength (tries - 1)
        else None

    button.onclick <-
        fun _ ->
            let count = readNumber "count" 1 1 HistorySize
            let order = readNumber "order" 2 1 3
            let maxLength = readNumber "maxLength" 280 10 1000

            if not (models.ContainsKey order) then
                models[order] <- Markov.buildModel order posts

            let texts = List.init count (fun _ -> next order maxLength 100) |> List.choose id
            List.iter addCard texts
            // 新しい結果が見える位置に戻す
            (element "output").scrollTop <- 0.0

            status.textContent <-
                if texts.Length = count then ""
                else sprintf "新しい文は %d 件しか出ませんでした" texts.Length

    button.disabled <- false
    status.textContent <- ""

loadJson "corpus.json" start (fun e -> status.textContent <- "読み込みに失敗しました: " + string e)
