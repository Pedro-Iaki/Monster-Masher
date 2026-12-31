---
name: feedback
description: Record user feedback about the Chimera prototype in the feedback/ folder - tagged, split by domain, with a summary and the verbatim original. Use whenever the user gives feedback, comments or review notes to be logged.
---

# Record feedback

Feedback lives in `feedback/`: one file per domain plus `feedback/README.md` (the index).

## Rules

1. **Do not reason about the topics** while recording, and do not start implementing them, unless the
   user asks for it in the same message. Recording is transcription plus light summarising.
2. **Keep the original text verbatim**: typos, casing, punctuation, odd quotes. Quote it as a
   blockquote (`> `), one `>` line per original paragraph; keep indentation of indented lines.
3. **One idea per tag.** Split a long message into several entries when it covers separate points.
   Keep a point together when its sentences depend on each other. Instructions that are requests for
   work (e.g. "make a skill for X") are not feedback: do the work instead of logging them.
4. **Tags are global and sequential**: `FB-<n>`, next number = highest existing + 1. Never reuse or
   renumber. An entry keeps its tag if it moves to another domain file.
5. **Cross-reference** related entries in the summary ("See FB-15", "Related to FB-05") when the user
   mentions earlier feedback or the link is explicit.

## Entry format

````markdown
---

## FB-21 · `topic-label`

**Summary:** One or two plain sentences. Use a short bullet list when there are several parts.

**Original:**
> verbatim text
````

- `topic-label`: short kebab-case label. Reuse an existing label when it fits (see the index).
- Summaries are short, neutral and faithful: no added opinions, no solutions.

## Domains (files)

| File | Use for |
|---|---|
| `content-pipeline.md` | content formats, schemas, codegen, loading |
| `designer-tooling.md` | tooling UI, balance profiles, data exploration, designer options and toggles |
| `gameplay.md` | game rules, genomes, tests/scenarios, behavior alternatives |
| `code-architecture.md` | code quality, data structures, libraries, performance architecture |
| `docs-process.md` | spec docs, formatting, working process |

A new domain file is fine when feedback clearly fits none of these: same header layout
(`# Feedback: <Domain>`, one-line scope, link back to the index), and add it to the index's Domains table.

## Steps

1. Read `feedback/README.md` to get the next tag and existing topic labels.
2. Append each entry, in tag order, to the end of its domain file.
3. Update `feedback/README.md`: the Tags column of the Domains table and one row per new entry in
   "All entries" (tag, domain link, topic, one-line summary under ~110 characters, written by hand).
4. Tell the user the new tags and where each went. Nothing else.
