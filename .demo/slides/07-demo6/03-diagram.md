---
theme: default
layout: default
---

# Demo 6: One allowed, one refused

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    subgraph ENG[engineering]
      W1(MultiAppJumpWorkflow)
      W2(RestrictedScanWorkflow)
    end
    subgraph NAV[navigation]
      P(PlotCourseActivity)
      S(ScanSectorActivity)
    end
    W1 -->|allowed| P
    W2 -.->|refused| S

    classDef default stroke:#41bd9b,stroke-width:1px
    style ENG fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    style NAV fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle 0 stroke:#41bd9b,stroke-width:1px
    linkStyle 1 stroke:#dc3545,stroke-width:1px
```

The policy names one activity. Everything else into `navigation` is refused.
