namespace kparser2.Ingest

open System
open System.Threading
open System.Threading.Channels
open kparser2.Protocol
open NetMQ
open NetMQ.Sockets

type ZmqSubscriberDiagnostics =
    { Connected: bool
      PacketsReceived: int
      RawFramesReceived: int
      ParseErrors: int
      Reconnects: int
      LastError: string
      LastSessionUuid: string }

type ZmqSubscriber(subEndpoint: string) =
    let channel = Channel.CreateUnbounded<PacketEvent>()
    let cts = new CancellationTokenSource()
    let reconnectSignal = new AutoResetEvent(false)
    let mutable packetsReceived = 0
    let mutable rawFramesReceived = 0
    let mutable parseErrors = 0
    let mutable reconnects = 0
    let mutable lastError = ""
    let mutable connected = false
    let mutable lastSessionUuid = ""

    let handleMessage (msg: NetMQMessage) =
        rawFramesReceived <- rawFramesReceived + 1

        if msg.FrameCount >= 2 then
            let topic = msg.[0].ConvertToString()
            let metaJson = msg.[1].ConvertToString()

            let data =
                if msg.FrameCount >= 3 then
                    msg.[2].ToByteArray()
                else
                    Array.empty

            try
                let meta = PacketMeta.parseString metaJson
                let evt = PacketMeta.toEvent topic meta data
                lastSessionUuid <- evt.SessionUuid
                channel.Writer.TryWrite(evt) |> ignore
                packetsReceived <- packetsReceived + 1
            with ex ->
                parseErrors <- parseErrors + 1
                lastError <- ex.Message
        else
            lastError <- $"Unexpected frame count: {msg.FrameCount}"

    let runSocket () =
        use socket = new SubscriberSocket()
        socket.Options.ReceiveHighWatermark <- 5000
        socket.Subscribe("") |> ignore
        socket.Connect(subEndpoint)

        // Keep the socket on its owning thread. An idle feed must still service
        // stop and reconnect requests without waiting for another game packet.
        let pollInterval = TimeSpan.FromMilliseconds(100.0)
        let mutable msg = new NetMQMessage()
        connected <- true

        try
            while not cts.IsCancellationRequested && reconnectSignal.WaitOne(0) = false do
                try
                    if socket.TryReceiveMultipartMessage(pollInterval, &msg) then
                        handleMessage msg
                with
                | :? TerminatingException -> ()
                | :? ObjectDisposedException -> ()
                | _ when cts.IsCancellationRequested -> ()
                | ex ->
                    lastError <- ex.Message
        finally
            connected <- false

    let worker =
        Thread(
            fun () ->
                try
                    while not cts.IsCancellationRequested do
                        runSocket()

                        if cts.IsCancellationRequested then
                            ()
                        else
                            reconnects <- reconnects + 1
                            cts.Token.WaitHandle.WaitOne(250) |> ignore
                finally
                    channel.Writer.TryComplete() |> ignore
        )

    do
        worker.IsBackground <- true
        worker.Start()

    member _.Packets = channel.Reader

    member _.Diagnostics =
        { Connected = connected
          PacketsReceived = packetsReceived
          RawFramesReceived = rawFramesReceived
          ParseErrors = parseErrors
          Reconnects = reconnects
          LastError = lastError
          LastSessionUuid = lastSessionUuid }

    member _.Reconnect() =
        reconnectSignal.Set() |> ignore

    member _.Stop() =
        cts.Cancel()
        if worker.Join(TimeSpan.FromSeconds(2.0)) then
            cts.Dispose()
            reconnectSignal.Dispose()
