# Publish

Shares one subscription to a stream among several subscribers, and starts it when told to.

<div class="trill-marbles" data-op="publish"></div>

`Publish()` returns a stream that sends nothing until its `Connect()` is called. `Connect()` subscribes to the source once, and every subscriber the published stream has at that moment receives the source's events. A subscriber added after `Connect()` receives only the events still to come, so if the stream has end edges, it can receive an end edge without the start edge before it.

```csharp
var shared = input.Publish();
shared.Where(e => e.Key == "a").ToStreamEventObservable().Subscribe(e => Console.WriteLine(e));
shared.Where(e => e.Value > 2).ToStreamEventObservable().Subscribe(e => Console.WriteLine(e));
shared.Connect();
```

The diagram's output is its input: the page subscribes to the published stream, then connects it.

[Multicast](multicast.md) shares a stream among the branches of one query. `Publish` shares it among subscriptions you make yourself, and you call `Connect()`.

**Definition:** none in verification snapshot 2.

[!include[Overloads](../../generated/overloads/publish.md)]

**See also:** [Multicast](multicast.md), [Cache](cache.md)
