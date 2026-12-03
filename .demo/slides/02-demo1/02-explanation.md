---
theme: default
layout: default
---

# Chaining

A workflow calls its activities one after the other. Each call returns a result, and
the result feeds the next call. The engine records every one, so the sequence is
replayable rather than remembered.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    A(Activity) --> B(Activity) --> C(Activity) --> D(Activity)

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

**Use it when** the steps have an order and each one needs the one before it.
