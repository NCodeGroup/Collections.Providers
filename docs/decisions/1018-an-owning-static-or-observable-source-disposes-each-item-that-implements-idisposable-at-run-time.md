# 1018. An owning static or observable source disposes each item that implements IDisposable at run time

- **Status:** Accepted (amends 1009; amended by 1027)
- **Date:** 2026-12-04
- **Deciders:** @polewskm (maintainer)

## Context

[ADR-1009](1009-owns-decides-who-disposes-a-data-source-or-its-items.md) says `owns` on a static or observable source
means the items, and that `Dispose` disposes each item "when the items are `IDisposable`". The code read that as a
property of the declared item type: it disposed only when the collection was an `IEnumerable<IDisposable>`, which a
`StaticCollectionDataSource<object>` or an interface item type without `IDisposable` is not, and which covariance denies
to a struct item type. The classes' XML docs promised "any items that implement `IDisposable`", and the factory's XML
docs said the collection itself was disposed, which neither source does.

The static source also marked itself disposed only when it owned its items, and kept serving `Collection` afterwards,
while every other source throws `ObjectDisposedException` from `Collection` once disposed.

## Decision

- An owning static or observable source disposes each item that implements `IDisposable` at run time, whatever `T` is
  declared as, and skips every other item. A struct item is disposed through its boxed copy. The collection itself is
  never disposed.
- `StaticCollectionDataSource<T>` marks itself disposed on its first `Dispose`, whether or not it owns its items, and
  `Collection` throws `ObjectDisposedException` afterwards, as on every other source. `Dispose` stays idempotent.
- The XML docs on both sources and on `ICollectionDataSourceFactory.CreateStatic` and `CreateObservable` say this, and
  so does the site's page on ownership.

- The change ships as a patch release, because it brings the code to what the classes' XML docs always promised, "any
  items that implement `IDisposable`", as [ADR-1017](1017-a-public-constructor-or-factory-method-rejects-a-null-argument-it-cannot-use.md)
  did for null arguments; its changelog entry still marks it as a breaking change for a caller that relied on the old
  behavior.

## Options considered

- Keeping the declared-type check and fixing the docs. Rejected: a caller who passes `object` items that implement
  `IDisposable` to an owning source expects them disposed, and the check silently leaks them.
- Leaving `Collection` readable on a disposed static source. Rejected: it makes one source differ from the rest, and a
  reader that holds a disposed source gets items it no longer owns.

## Consequences

- After disposal `Collection` throws `ObjectDisposedException` on every source, the static one included.
- A caller that read `Collection` from a disposed static source must read it before disposing.

## References

- [StaticCollectionDataSource.cs](../../src/NCode.LiveCollections/DataSources/StaticCollectionDataSource.cs)
- [ObservableCollectionDataSource.cs](../../src/NCode.LiveCollections/DataSources/ObservableCollectionDataSource.cs)
- [ICollectionDataSourceFactory.cs](../../src/NCode.LiveCollections.Abstractions/ICollectionDataSourceFactory.cs)
- [StaticCollectionDataSourceTests.cs](../../tests/NCode.LiveCollections.Tests/DataSources/StaticCollectionDataSourceTests.cs)
- [ObservableCollectionDataSourceTests.cs](../../tests/NCode.LiveCollections.Tests/DataSources/ObservableCollectionDataSourceTests.cs)
- [#111](https://github.com/NCodeGroup/LiveCollections/issues/111)
