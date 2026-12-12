# Cache

Runs a query once, stores its events, and replays them to every subscriber.

<div class="trill-marbles" data-op="cache"></div>

`Cache()` subscribes to the stream when it is called, and returns only when the stream completes. It returns a `StreamCache`, which is itself a stream: each subscription to it replays the stored events, without running the query again. A stream that does not complete keeps the call waiting.

`Cache(limit)` stores the stream's first `limit` events and leaves out the events after them. Everything else is stored as it arrives, before and after those events: punctuations and the stream's completion. A punctuation does not count toward the limit. A limit at or above the number of events stores the same as `Cache()`. The default, 0, stores them all. In the diagram (limit 2), the cache keeps `a:1` and `b:2` and drops `a:3`.

Two more options:

- `coalesceEndEdges: true` turns each start edge and its end edge into one interval event before storing them.
- `inferProperties: true` checks the stored events, so that later operators know whether they all last the same time. If every stored event is an interval and all have the same length, the cache reports that constant duration, and if every stored event is a start edge, the duration is `StreamEvent.InfinitySyncTime`. Otherwise, as when the cache holds an end edge, intervals of different lengths or no events, the cache keeps the properties of the stream it stores.

> **Columnar mode differs with `coalesceEndEdges`:** in columnar mode, `Cache(coalesceEndEdges: true)` throws `InvalidOperationException` for a class payload with default equality, such as `Ev`. Row mode stores the intervals. To avoid it, call `SetProperty().PayloadEqualityComparer` before `Cache`, with a comparer that compares the payload's fields, or run in row mode. (#164)

**Definition:** [Cache](https://github.com/pcshrosbree/Trill/blob/bb3aff25b8fb9b8e4d84831c755ac8ebd034c60b/verification/definitions/Cache.md) in verification snapshot 1.

**See also:** [Multicast](multicast.md), [Publish](publish.md), [GetProperties](get-properties.md)
