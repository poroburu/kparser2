namespace kparser2.Analytics.Tests

open System
open System.IO
open System.Threading.Channels
open NetMQ
open NetMQ.Sockets
open Xunit
open kparser2.Core
open kparser2.Ingest
open kparser2.Protocol

type private TestPacketSource(events: PacketEvent list) =
    let channel = Channel.CreateUnbounded<PacketEvent>()

    do
        events |> List.iter (fun evt -> channel.Writer.TryWrite(evt) |> ignore)
        channel.Writer.TryComplete() |> ignore

    interface IPacketSource with
        member _.Packets = channel.Reader
        member _.WaitForCompletion() = ()
        member _.Dispose() = ()

module private LiveBoundary =
    let eventFor messageId =
        { Topic = "kpacket.v1.world.s2c"
          Timestamp = messageId
          Direction = PacketDirection.Incoming
          PacketType = "world"
          PacketId = 0x0017us
          PacketName = "GP_SERV_COMMAND_CHAT_STD"
          Size = 4u
          Injected = false
          Blocked = false
          MessageId = messageId
          SessionUuid = "session-a"
          Version = "test"
          Data = [| 0uy |] }

    let readAll (reader: ChannelReader<PacketEvent>) =
        let mutable result = []
        let mutable running = true

        while running do
            if reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult() then
                let mutable evt = Unchecked.defaultof<PacketEvent>
                while reader.TryRead(&evt) do
                    result <- evt :: result
            else
                running <- false

        List.rev result

module LiveBoundaryTests =
    [<Fact>]
    [<Trait("Category", "Integration")>]
    let ``live subscriber reconnects on a quiet feed and receives three-frame packets`` () =
        let sample = Path.Combine(AppContext.BaseDirectory, "fixtures", "sessions", "sample.ndjson")
        let topic, meta, payload = Ndjson.readAll sample |> Seq.head
        use publisher = new XPublisherSocket()
        let port = publisher.BindRandomPort("tcp://127.0.0.1")
        use source = new LivePacketSource($"tcp://127.0.0.1:{port}")
        let packets = (source :> IPacketSource).Packets

        let checkSubscription () =
            // XPUB can send an unsubscribe for the old connection before the new subscription.
            let mutable subscription = Array.empty<byte>
            let receive () =
                Assert.True(publisher.TryReceiveFrameBytes(TimeSpan.FromSeconds(5.0), &subscription),
                            "Timed out waiting for a loopback subscription")
            receive ()
            if subscription = [| 0uy |] then receive ()
            Assert.Equal<byte>([| 1uy |], subscription)
            publisher.SendMoreFrame(topic).SendMoreFrame(meta).SendFrame(payload)
            use timeout = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(5.0))
            let received = packets.ReadAsync(timeout.Token).AsTask().GetAwaiter().GetResult()
            Assert.Equal(topic, received.Topic)
            Assert.Equal(0x0017us, received.PacketId)
            Assert.Equal("fixture", received.SessionUuid)
            Assert.Equal<byte>(payload, received.Data)

        checkSubscription ()
        source.Reconnect()
        checkSubscription ()
        Assert.Equal(1, source.Diagnostics.Reconnects)

    [<Fact>]
    let ``hello exposes the relay message boundary`` () =
        let response =
            """{"version":"1","session_uuid":"session-a","last_message_id":42,"capabilities":{"message_id_cursor":true}}"""

        let hello = ConnectionProbe.tryParseHello response

        Assert.True(hello.IsSome)
        Assert.Equal("session-a", hello.Value.session_uuid)
        Assert.Equal(42UL, hello.Value.last_message_id)
        Assert.True(ConnectionProbe.hasMessageCursor hello.Value)

    [<Fact>]
    let ``legacy hello without cursor capability is rejected`` () =
        let response =
            """{"version":"1","session_uuid":"session-a","last_message_id":0,"capabilities":{"echo":true}}"""

        let hello = ConnectionProbe.tryParseHello response

        Assert.True(hello.IsSome)
        Assert.False(ConnectionProbe.hasMessageCursor hello.Value)
        Assert.True(ConnectionProbe.boundaryCapabilityFromHello hello |> Result.isError)

    [<Fact>]
    let ``desktop source excludes the boundary and earlier messages`` () =
        let source =
            new DesktopPacketSource(
                (new TestPacketSource([ LiveBoundary.eventFor 41UL
                                        LiveBoundary.eventFor 42UL
                                        LiveBoundary.eventFor 43UL ])
                 :> IPacketSource),
                IO.Path.GetTempFileName(),
                false,
                "session-a",
                42UL,
                true,
                "exact",
                "exact",
                "")

        try
            let events = LiveBoundary.readAll (source :> IPacketSource).Packets
            Assert.Equal< uint64 list >([ 43UL ], events |> List.map (fun evt -> evt.MessageId))
            Assert.Equal(43UL, source.LastMessageId)
        finally
            (source :> IDisposable).Dispose()

    [<Fact>]
    let ``degraded source keeps the session live without claiming a cursor partition`` () =
        let source =
            new DesktopPacketSource(
                (new TestPacketSource([ LiveBoundary.eventFor 41UL
                                        LiveBoundary.eventFor 42UL ])
                 :> IPacketSource),
                IO.Path.GetTempFileName(),
                false,
                "session-a",
                42UL,
                false,
                "degraded",
                "unavailable",
                "legacy kpacket")

        try
            let events = LiveBoundary.readAll (source :> IPacketSource).Packets
            Assert.Equal< uint64 list >([ 41UL; 42UL ], events |> List.map (fun evt -> evt.MessageId))
        finally
            (source :> IDisposable).Dispose()

    [<Fact>]
    let ``journal recovers once across a zone handoff and stops at real logout`` () =
        let path = Path.GetTempFileName()
        let handoff id state =
            { LiveBoundary.eventFor id with
                PacketId = 0x000Bus
                Data = [| 0x0Buy; 0x0Euy; 0uy; 0uy; state |] }
        let capture resume cursor events =
            use source =
                new DesktopPacketSource(new TestPacketSource(events), path, resume, "session-a",
                                        cursor, true, "exact", "exact", "")
            let rows = LiveBoundary.readAll (source :> IPacketSource).Packets
            Assert.Empty(source.Error)
            rows |> List.map (fun row -> row.MessageId), source.RecoveredPackets, source.Ended
        try
            let first, recovered, ended = capture false 40UL [LiveBoundary.eventFor 41UL; handoff 42UL 2uy]
            Assert.Equal<uint64 list>([41UL; 42UL], first)
            Assert.Equal(0L, recovered)
            Assert.False(ended)
            let rows, recovered, ended =
                capture true 42UL
                    [ LiveBoundary.eventFor 42UL
                      { LiveBoundary.eventFor 43UL with SessionUuid = "session-b" }
                      LiveBoundary.eventFor 44UL
                      handoff 45UL 1uy
                      LiveBoundary.eventFor 46UL ]
            Assert.Equal<uint64 list>([41UL; 42UL; 44UL; 45UL], rows)
            Assert.Equal(2L, recovered)
            Assert.True(ended)
            let saved =
                Ndjson.readAll path
                |> Seq.map (fun (_, meta, _) -> (PacketMeta.parseString meta).message_id)
                |> Seq.toList
            Assert.Equal<uint64 option list>(List.map Some rows, saved)
        finally
            File.Delete(path)

    [<Fact>]
    let ``capture header preserves boundary quality and reason`` () =
        let path = Path.GetTempFileName()

        try
            use writer = new StreamWriter(path)
            Ndjson.writeSessionHeaderWithBoundary
                writer
                None
                123L
                "session-a"
                42UL
                "degraded"
                "unavailable"
                "legacy kpacket"

            writer.Flush()
            writer.Dispose()
            let header = Ndjson.tryReadSessionHeader path

            Assert.True(header.IsSome)
            Assert.Equal("degraded", header.Value.boundary_mode)
            Assert.Equal("unavailable", header.Value.boundary_quality)
            Assert.Equal("legacy kpacket", header.Value.boundary_reason)
            Assert.Equal("session-a", header.Value.boundary_session_uuid)
            Assert.Equal(42UL, header.Value.boundary_message_id)
        finally
            File.Delete(path)
