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

// 参照する語数と1件の最大文字数は固定(画面はボタンだけにする)
let [<Literal>] Order = 2
let [<Literal>] MaxLength = 280
let [<Literal>] HistorySize = 20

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
    let model = Markov.buildModel Order posts
    let shown = HashSet<string>()
    let rng = Random()

    /// 原文の丸写しと表示済みの文を避けて1件作る
    let rec next tries =
        let text = Markov.generate Order MaxLength rng model

        if text <> "" && not (originals.Contains text) && shown.Add text then Some text
        elif tries > 1 then next (tries - 1)
        else None

    button.onclick <-
        fun _ ->
            match next 100 with
            | Some text ->
                addCard text
                status.textContent <- ""
            | None -> status.textContent <- "新しい文が出ませんでした"

    button.disabled <- false
    status.textContent <- ""

loadJson "corpus.json" start (fun e -> status.textContent <- "読み込みに失敗しました: " + string e)
