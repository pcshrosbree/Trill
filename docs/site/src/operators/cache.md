# Cache

Runs a query once, stores its events, and replays them to every subscriber.

<div class="trill-marbles" data-op="cache"></div>

`Cache()` subscribes to the stream when it is called, and returns only when the stream completes. It returns a `StreamCache`, which is itself a stream: each subscription to it replays the stored events, without running the query again. A stream that does not complete keeps the call waiting.

`Cache(limit)` stops storing once it has `limit` rows of the stream's batches, and drops the rest. A punctuation is a row too, so on a stream with punctuations, `Cache(limit)` can store fewer than `limit` events (#210). The default, 0, stores them all. In the diagram (limit 2), the cache keeps `a:1` and `b:2` and drops `a:3`.

Two more options:

- `coalesceEndEdges: true` turns each start edge and its end edge into one interval event before storing them.
- `inferProperties: true` checks the stored events, so that later operators know whether they all last the same time, but it has known faults. With `OnCompletedPolicy.EndOfStream`, the default for `ToStreamable()`, or with `OnCompletedPolicy.Flush`, it can miss a constant duration that every event has. It can mark a cache with no events as having a constant duration of 0 (#204). On an empty stream or a stream of start edges, it can throw `NullReferenceException` (#207).

> **Columnar mode differs with `coalesceEndEdges`:** in columnar mode, `Cache(coalesceEndEdges: true)` throws `InvalidOperationException` for a class payload with default equality, such as `Ev`. Row mode stores the intervals. To avoid it, call `SetProperty().PayloadEqualityComparer` before `Cache`, with a comparer that compares the payload's fields, or run in row mode. (#164)

**See also:** [Multicast](multicast.md), [Publish](publish.md), [GetProperties](get-properties.md)
