## What and why

<!-- What this changes and why. "Fixes #123" closes the issue when this lands. CONTRIBUTING.md says how changes land. -->

## Checklist

- [ ] **Tests:** a columnar change is tested in row, columnar and strict columnar mode, and checks `Config.RowModeReporter` where it matters which operators fall back to row mode. Each test isolates one guard.
- [ ] **Generated code:** a change to a `.tt` template makes the same change to its checked-in `.cs` file.
- [ ] **Diagrams:** if the change alters whether a diagram's row and columnar runs agree, or which diagrams fall back to row mode, `KnownDifferences` or `KnownRowModeFallbacks` in `docs/site/DiagramTests/BothModesTests.cs` is updated.

## Behaviour

- [ ] This changes Trill's behaviour. <!-- Say how. -->
- [ ] The change is breaking, as CONTRIBUTING.md defines it.
- [ ] AI tools wrote a substantial part of this change.
