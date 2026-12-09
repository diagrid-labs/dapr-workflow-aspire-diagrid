---
theme: default
layout: default
---

# Demo 4: JumpWorkflow

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    A(PlotCourse) --> B(ChargeWarpCore) --> C(AlignSensorArray) --> D(EngageJump)

    classDef default stroke:#41bd9b,stroke-width:1px
    style B stroke:#dc3545,stroke-width:2px
    style C stroke-dasharray:5 5
    style D stroke-dasharray:5 5
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

Each arrow is a recorded result handed to the next step.
