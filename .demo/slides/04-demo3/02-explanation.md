---
theme: default
layout: default
---

# Human in the loop

A workflow can stop and wait for an external event.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    A(Activity) --> W{{Wait for an event<br/>durable timer}} --> B(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

**Use it when** a process needs a decision from a person, or from a system that
answers in its own time. Waiting two minutes and waiting two weeks cost the same.
