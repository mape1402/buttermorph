# ButterMorph delivery standard replication (EC-344)

The evaluated nine shipping libraries retain their public IDs, net9/net10 targets,
modular references and snupkg outputs. Three applications and all test/reporting
tools are explicitly excluded from publication. Existing runtime, integration,
performance, Razor and content tests remain; no EC338 or product behavior change.

Source workflows are read-only, contain no publishing credential/login, source
branch/tag writes or public release uploads. Every main SHA retains its own
verification identity; PR supersession can cancel only PR verification. Restore
audits all severities/direct and transitive dependencies; complete filtered and
unfiltered reports are bound to every actual restored project/framework. Missing
or malformed coverage/audit evidence fails. All three existing net10 test suites
remain and new controlled read-only symbol checks cover the nine-package matrix.
Both shipping frameworks build; tests are not falsely described as net9 tests.

Coverage merges fresh library-only reports from the existing suites and requires
exactly all nine shipping assemblies. The inventory records the measured baseline
and proposed non-regression floors for PR peer agreement; no separate routine A2A
validation or coverage-negotiation loop is required. No original numeric gate is
weakened. Reporting tool SDK/runtime8 is auxiliary, not a shipping target.

The private controller adopts an explicitly evaluated profile, disabled until the
reviewed source/profile integration and first-run boundary. Its existing trusted
source-main adapter, not source-supplied JSON, selects the successful source SHA,
immutable publisher build version and private package graph/hash/privacy receipts.
Internal numbering does not choose a future public version or edit .release.

Accepted stable release source verification checks branch/marker/changelog only;
human/cohort authority remains private controller data. Public release requires
current complete-delivery human UAT acceptance and exact final qualification.
Snupkg capability is preserved with the reviewed public-only PE/PDB verifier;
no downloaded assembly is executed. Controlled HTTP/synthetic package envelopes
are not live public symbol availability or private-feed publication proof.

Run python -m unittest discover -s eng/tests -v, then eng/verify.py restore,
build, test, analyzers and eng/audit.py. Use the same verification version through
restore/build/test/pack; no source version provider, stable marker or library
dependency pin is changed. Publisher integration remains rebase only after gates.
Rollback before integration reverts only this source/profile migration; existing
packages, database data, environments and unrelated branches stay untouched.

Measured baseline:9713/12014lines (80.8473%) and4007/5868branches (68.2856%). New non-regression floors:80%lines/68%branches, submitted with this PR for peer agreement. Existing workflow had no numeric gate.
