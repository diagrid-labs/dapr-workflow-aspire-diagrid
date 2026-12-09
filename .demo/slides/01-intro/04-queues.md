---
theme: default
layout: default
---

# Queues deliver. They do not remember the context.

- A queue tells you a message arrived, not where the process was.

- So the state lands in your services: a status column, a retry counter, a handler per failure.

- It's the choreography vs orchestration problem

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    subgraph WHERE[where is the process?]
      direction LR
      A(A: status column) -->|queue| B(B: retry counter) -->|queue| C(C: compensation)
    end

    classDef default stroke:#41bd9b,stroke-width:1px
    style WHERE fill:none,stroke:#F0C75E,stroke-width:1px,rx:12,ry:12
    linkStyle default stroke:#41bd9b,stroke-width:1px
```
