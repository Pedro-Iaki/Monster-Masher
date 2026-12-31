# Feedback: Content pipeline

Content formats, schemas, code generation, content loading.

Index of all feedback: [README.md](README.md).

---

## FB-01 · `content-format`

**Summary:** JSON is not optimal for game content. Use Parquet or another fitting alternative.

**Original:**
> Should use parquets instead of json for game content and such, or a fitting alternative. Json is not optimal.

---

## FB-11 · `codegen`

**Summary:**
- Code generation can make several steps safer and more dynamic without sacrificing performance.
- A script could generate the content models (ContentDtos) from the current state of the JSON files, inferring types, with overrides for edge cases.
- This would also allow unit testing the schema itself and setting up health and integrity checks on the content database. Relevant when reconsidering ContentException.cs.

**Original:**
> Codegen can be used to make several steps here safer and more dynamic without sacrificng performance.
> ContentDtos is a valid approach but using CodeGen we could dynamically write these models to code with a script run which updates them based on the current state of the jsons. They would have to infer types from json, but an override for edge cases can be made to handle these exceptions.
>     This behavior also allows us to unit test the schema itself, and setting up health and integrity checks on the content database. This is particularly interesting when reconsidering ContentException.cs
