# Trying the app on a test tenant

A new test tenant has little for the app's pages to show. This says what each page needs in the
tenant, and where it comes from: the Terraform here, a few clicks, or a device onboarded to
Defender. Sign in through [the app registration](app-registration/README.md) (a profile with
`"auth": "interactive"`): the Azure CLI's own sign-in cannot reach every page.

| Page | Needs in the tenant | Where it comes from |
|---|---|---|
| PIM | Roles you are eligible for, in Azure, Entra and PIM for Groups | [`pim-demo`](pim-demo/README.md) (its Entra and Groups parts need a service principal or the portal) |
| Approvals | A request from someone else, for a role whose settings ask you to approve | By hand: a second user, and a role's PIM settings naming you as approver |
| Conditional Access | Policies | [`conditional-access-demo`](conditional-access-demo/README.md) |
| Users | Users, and their sign-ins | Your own account is enough |
| Devices, Alerts, a device's vulnerabilities | Devices onboarded to Defender for Endpoint | Onboard a device. Vulnerabilities come some hours after it first reports |
| Incidents, Timeline, Pivot, Hunting | Incidents, and rows in the advanced hunting tables | An onboarded device, and Microsoft's detection test on it |
| Hunting in a workspace, a runbook's `ingestion` step | A Log Analytics or Microsoft Sentinel workspace with data | The profile's `workspace`; you need Log Analytics Reader on it |
| Indicators | An indicator | The Defender portal: **Settings**, **Endpoints**, **Indicators** |
| Detections | Custom detection rules | The Defender portal, from a hunting query |
| Cases | A case | The Defender portal |
| Expiry | App registrations with secrets or certificates, and Key Vaults | The profile's `vaults` ([`expiry-demo`](expiry-demo/README.md) makes an open one with a secret); you need a role on each vault's data, and its firewall must let you in |
| Defender for Cloud | A subscription with resources in it | Its recommendations come by themselves |
| Jira | A Jira site, and a project with issues | The `atlassian` settings and an API token |
| Client analyzer | An MDE Client Analyzer result | Microsoft's MDE Client Analyzer, run on a device. Its results hold tenant and device ids: keep them out of repositories |

The Devices page also reads Intune, which needs a device enrolled there; without one it says so
and shows the rest.

The app's writes (activating your own PIM roles, approving, changing incidents) need the
registration's `write_permissions`.

[`store-publisher`](store-publisher/README.md) is not for a test tenant: it is the app registration
the release workflow sends packages to the Microsoft Store as.

## When the test or the demo is over

Destroy each demo with the state it was made with (`terraform destroy` in its folder): the PIM
demo's Azure eligibility and group, the Conditional Access policy, its named location and its
group, and the Key Vault, which is purged as it goes. What was made by hand is not in any state,
so it goes by hand: Entra role eligibilities and PIM for Groups assignments added in the portal,
indicators, custom detection rules, cases, a Jira project, and devices onboarded to Defender
(offboard them with the offboarding package, then delete the machines).

Keep [the app registration](app-registration/README.md#keeping-it-and-removing-it) while the app is
used on the tenant, with `write_permissions` off unless changes are sent from it.
