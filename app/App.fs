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

/// 入力欄の値を範囲内の整数にする
let readNumber id fallback minimum maximum =
    match Int32.TryParse((element id :?> HTMLInputElement).value) with
    | true, v -> min maximum (max minimum v)
    | _ -> fallback

let addCard (text: string) =
    let card = document.createElement "li"
    let body = document.createElement "p"
    // 本文は textContent で入れる(HTMLとして解釈させない)
    body.textContent <- text
    let copy = document.createElement "button" :?> HTMLButtonElement
    copy.textContent <- "コピー"
    copy.onclick <- fun _ -> copyText text (fun () -> copy.textContent <- "コピーしました")
    card.appendChild body |> ignore
    card.appendChild copy |> ignore
    results.appendChild card |> ignore

let start (posts: string[][]) =
    let originals = HashSet<string>(posts |> Array.map (String.concat ""))
    let models = Dictionary<int, Dictionary<string, ResizeArray<string>>>()
    let rng = Random()

    let run () =
        let count = readNumber "count" 10 1 50
        let order = readNumber "order" 2 1 3
        let maxLength = readNumber "maxLength" 280 1 1000

        if not (models.ContainsKey order) then
            models[order] <- Markov.buildModel order posts

        // 原文の丸写しと重複は捨てる
        let found = HashSet<string>()
        let mutable tries = count * 100
        results.textContent <- ""

        while found.Count < count && tries > 0 do
            tries <- tries - 1
            let text = Markov.generate order maxLength rng models[order]

            if text <> "" && not (originals.Contains text) && found.Add text then
                addCard text

        status.textContent <-
            if found.Count < count then
                sprintf "新しい文は %d 件しか生成できませんでした" found.Count
            else
                ""

    button.onclick <- fun _ -> run ()
    button.disabled <- false
    run ()

loadJson "corpus.json" start (fun e -> status.textContent <- "読み込みに失敗しました: " + string e)
