---
theme: default
layout: default
---

# JumpWorkflow

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    A(PlotCourse) --> B(ChargeWarpCore) --> C(AlignSensorArray) --> D(EngageJump)

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

Each arrow is a recorded result handed to the next step.
