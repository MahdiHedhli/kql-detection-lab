# ATTACK-COVERAGE

| Query | ATT&CK |
| --- | --- |
| `identity/success-after-failures-same-ip.kql` | `T1110`, `T1078` |
| `identity/new-country-or-ip-success.kql` | `T1078` |
| `exchange-online/external-forwarding-inbox-rules.kql` | `T1114.003` |
| `exchange-online/mailbox-delegation-and-forwarding-changes.kql` | `T1098`, `T1114` |
| `service-principals/new-ip-or-resource-service-principal-signins.kql` | `T1078.004` |
| `service-principals/high-value-resource-service-principal-access.kql` | `T1078.004` |
| `privilege-escalation/after-hours-role-management-changes.kql` | `T1078`, `T1098` |
| `privilege-escalation/sensitive-role-assignments.kql` | `T1078`, `T1098` |
| `initial-access/phish-delivered-and-clicked.kql` | `T1566` |
| `initial-access/credential-lure-subject-spikes.kql` | `T1566.001`, `T1566.002` |
| `incident-triage/alert-entity-expansion.kql` | `triage pivot` |
| `incident-triage/user-device-mail-timeline-pivot.kql` | `triage pivot` |
| `application-exploitation/artex-cyberstrikeai/ingress/01_gateway_waf.kql` | `T1190` (exploit attempt) |
| `application-exploitation/artex-cyberstrikeai/ingress/02_langflow_login_retry.kql` | Authentication triage pivot |
| `application-exploitation/artex-cyberstrikeai/endpoint/01-service-child.kql` | `T1059` (shell branch), `T1082` (system discovery branch) |
| `application-exploitation/artex-cyberstrikeai/endpoint/02-child-public-connection.kql` | Egress triage pivot |
| `application-exploitation/artex-cyberstrikeai/cyberstrikeai/peer-writes.kql` | `T1505.003` (possible web shell placement) |
| `application-exploitation/nemesiis/queries/01-iis-request.kql` | `T1190` (attempt lead) |
| `application-exploitation/nemesiis/queries/02-carrier-read.kql` | `T1190` (host evidence for investigation) |
| `application-exploitation/nemesiis/queries/03-worker-process.kql` | `T1059`, `T1082`, `T1552.001` (candidate behavior by branch) |
| `application-exploitation/nemesiis/queries/04-rapid-compile.kql` | `T1190`, `T1059` (when the child is a command interpreter) |
| `application-exploitation/nemesiis/queries/05-temp-compile.kql` | `T1190`, `T1059` (candidate compile and execution sequence) |
| `application-exploitation/nemesiis/queries/06-served-writes.kql` | `T1505.003` (possible web shell placement) |
| `application-exploitation/nemesiis/queries/07-scoped-hashes.kql` | Investigation pivot |
| `application-exploitation/nemesiis/queries/08-vb-history.kql` | `T1190` (compilation context only) |
