module Main

open Feliz
open Elmish
open Feliz.UseElmish
open Fable.Core
open Fable.Core.JsInterop

[<Emit("window.addEventListener($0, $1)")>]
let private addEventListener (event: string) (handler: obj -> unit) : unit = jsNative

[<Emit("window.removeEventListener($0, $1)")>]
let private removeEventListener (event: string) (handler: obj -> unit) : unit = jsNative

[<Emit("window.dispatchEvent(new CustomEvent($0))")>]
let private dispatchCustomEvent (name: string) : unit = jsNative

// --- Types ---

type State = { Count: int }

type Msg =
    | Increment
    | GotWindowEvent

// --- Elmish ---

let init () = { Count = 0 }, Cmd.none

let update msg state =
    match msg with
    | Increment -> { state with Count = state.Count + 1 }, Cmd.none
    | GotWindowEvent -> { state with Count = state.Count + 1 }, Cmd.none

let subscribe (_model: State) : Sub<Msg> = [
    [ "my-custom-event" ],
    fun dispatch ->
        let handler =
            fun (_: obj) ->
                printfn "[sub] handler fired! (if child is unmounted this proves the listener was not removed)"
                dispatch GotWindowEvent

        addEventListener "my-custom-event" handler
        printfn "[sub] listener ADDED"

        { new System.IDisposable with
            member _.Dispose() =
                printfn "[sub] listener REMOVED ← should print on unmount, never does"
                removeEventListener "my-custom-event" handler
        }
]

// --- Child component using withSubscription ---

type Child =
    [<ReactComponent>]
    static member render() =
        let state, dispatch = React.useElmish (init, update, subscribe)

        Html.div [
            prop.children [
                Html.p $"Event count: {state.Count}"
                Html.button [ prop.text "Increment"; prop.onClick (fun _ -> dispatch Increment) ]
            ]
        ]

// --- Parent with mount/unmount toggle ---

type App =
    [<ReactComponent>]
    static member render() =
        let showChild, setShowChild = React.useState true

        Html.div [
            prop.children [
                Html.button [
                    prop.text (if showChild then "Unmount child" else "Mount child")
                    prop.onClick (fun _ -> setShowChild (not showChild))
                ]

                Html.button [
                    prop.text "Fire window event"
                    prop.onClick (fun _ -> dispatchCustomEvent "my-custom-event")
                ]

                if showChild then
                    Child.render ()
            ]
        ]

// --- Mount ---

[<Import("createRoot", "react-dom/client")>]
let private createRoot: obj -> obj = jsNative

[<Emit("document.getElementById($0)")>]
let private getElementById (id: string) : obj = jsNative

let private root = createRoot (getElementById "feliz-app")
root?``render`` (App.render ())
