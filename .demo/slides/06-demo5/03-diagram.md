---
theme: default
layout: default
---

# MultiAppJumpWorkflow

```mermaid
%%{init: {'theme':'dark'}}%%
flowchart LR
    subgraph NAV[navigation]
      P(PlotCourse)
    end
    subgraph ENG[engineering]
      W((MultiAppJumpWorkflow)) --> C(ChargeWarpCore) --> A(AlignSensorArray) --> E(EngageJump)
    end
    W -.->|TargetAppId| P
    P -.->|course| C

    classDef default stroke:#41bd9b,stroke-width:2px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The activity name is the same in both apps. `TargetAppId` decides which one runs.
