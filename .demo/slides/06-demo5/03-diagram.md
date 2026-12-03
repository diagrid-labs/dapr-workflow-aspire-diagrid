---
theme: default
layout: default
---

# Demo 5: MultiAppJumpWorkflow

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    subgraph NAV[navigation]
      P(PlotCourse)
    end
    subgraph ENG[engineering]
      W(MultiAppJumpWorkflow)
      C(ChargeWarpCore) --> A(AlignSensorArray) --> E(EngageJump)
    end
    W -.->|first, TargetAppId| P
    P -->|course| C

    classDef default stroke:#41bd9b,stroke-width:1px
    style NAV fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    style ENG fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

The activity name is the same in both apps. `TargetAppId` decides which one runs.
