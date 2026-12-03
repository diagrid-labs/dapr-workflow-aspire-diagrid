---
theme: default
layout: default
---

# Fan-out and fan-in

A workflow can schedule several activities before it awaits any of them, then wait
for all of them at once. They run in parallel, so the run takes as long as the
slowest step rather than the sum of them.

```mermaid
%%{init: {'theme':'dark', 'flowchart': {'subGraphTitleMargin': {'top': 10, 'bottom': 6}}}}%%
flowchart LR
    W(Workflow) --> A(Activity) --> J(Workflow)
    W --> B(Activity) --> J
    W --> C(Activity) --> J

    classDef default stroke:#41bd9b,stroke-width:1px
    linkStyle default stroke:#41bd9b,stroke-width:1px
```

**Use it when** the steps do not depend on each other and you need all of their
results before carrying on.
