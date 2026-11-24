# Cloud Edit Recipes

> Alcance del proyecto: leer primero [unity-cli](../SKILL.md). Esta receta es condicional; no concede permisos de instalación, edición, suites generales o Git/VCS. Si Git está prohibido, tampoco usar wrappers ni funciones que lo consulten indirectamente.

## Common workflows

### Inspect cloud builds or Pipeline Automation resources

Read [cloud-automation.md](cloud-automation.md) for every read-only
command in both groups, context/authentication, per-command filters and sorting,
output fields, pagination (including the leaves that refuse `--page`/`--limit`
rather than ignoring them), errors, and redaction. `pipeline cloud-build` reads Build Automation;
`pipeline automation` reads Pipeline Automation. Neither needs a running Editor
or the local Pipeline package. Use numeric organization IDs for service accounts.
These commands don't trigger builds/jobs, fetch logs/artifacts, or change
configuration.

JSON/NDJSON return full API-shaped results under `data`, as Collab does; NDJSON
has one terminal result, without item frames. Preserve native fields and free-form
metadata, subject to the reference's bounded secret protections and public-API
redaction assumption. Table projections remain separate. Explicit local build
targets retain `_local`; missing targets aren't local. These conventions apply
to follow-up cloud-automation work too.
