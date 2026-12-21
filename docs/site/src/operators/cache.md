# Cache

Runs a query once, stores its events, and replays them to every subscriber.

<div class="trill-marbles" data-op="cache"></div>

`Cache()` subscribes to the stream when it is called, and returns only when the stream completes. It returns a `StreamCache`, which is itself a stream: each subscription to it replays the stored events, without running the query again. A stream that does not complete keeps the call waiting.

`Cache(limit)` stores the stream's first `limit` events and leaves out the events after them. Everything else is stored as it arrives, before and after those events: punctuations and the stream's completion. A punctuation does not count toward the limit. A limit at or above the number of events stores the same as `Cache()`. The default, 0, stores them all. In the diagram (limit 2), the cache keeps `a:1` and `b:2` and drops `a:3`.

Two more options:

- `coalesceEndEdges: true` turns each start edge and its end edge into one interval event before storing them.
- `inferProperties: true` checks the stored events, so that later operators know whether they all last the same time. If every stored event is an interval and all have the same length, the cache reports that constant duration, and if every stored event is a start edge, the duration is `StreamEvent.InfinitySyncTime`. Otherwise, as when the cache holds an end edge, intervals of different lengths or no events, the cache keeps the properties of the stream it stores.

> **`coalesceEndEdges` on a class payload:** for a class that Trill compares by its members, such as `Ev` ([How Trill compares keys and payloads](../equality.md)), `Cache(coalesceEndEdges: true)` turns edges into intervals in [row mode](../row-mode.md#fallback-or-refusal) even when row mode is not forced, and stores the same intervals as row mode. `Config.RowModeReporter` reports the fallback as `NotSupported`, naming `EndEdgeFreeOutputStreamable`. With a comparer set by `SetProperty().PayloadEqualityComparer` before `Cache`, whose expressions only read the payload's fields or properties, nothing falls back. A class whose `Equals` override compares references falls back in the same way. The payloads are then rebuilt from columns as new objects, so an end edge that carries its start edge's object no longer finds that start edge, though row mode matches the two. `Cache(coalesceEndEdges: true)`, which runs the query when it is called, then throws `InvalidOperationException` ("Found end edge without corresponding start edge"), where row mode stores the intervals.

**Definition:** [Cache](https://github.com/pcshrosbree/Trill/blob/9deafe609b5f8142110a273defc63d3131dfb2b6/verification/definitions/Cache.md) in verification snapshot 3.

[!include[Overloads](../../generated/overloads/cache.md)]

**See also:** [Multicast](multicast.md), [Publish](publish.md), [GetProperties](get-properties.md)
