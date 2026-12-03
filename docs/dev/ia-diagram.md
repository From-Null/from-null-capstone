# Information Architecture Diagram

```mermaid
flowchart TD
    Home[Home Screen] --> Library[Cell Library]
    Home --> Compare[Compare Cells]
    Home --> Tutorial
    Home --> AR[AR Viewer]
    Home --> Settings
    Library --> Viewer[Cell Viewer]
    Viewer --> AR
    Compare --> Similarities
    Compare --> Differences
    Tutorial --> AR
    Settings -- Replay tutorial --> Tutorial
    Settings -- Recalibrate --> AR
```
