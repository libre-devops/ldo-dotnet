# Detections

The Detections page lists the tenant's custom detection rules in Defender XDR, as
`ldo xdr detections list` and `show` do, and turns any of them into the YAML
[terraform-msgraph-xdr-custom-detection-rules](https://github.com/libre-devops/terraform-msgraph-xdr-custom-detection-rules)
reads, as `show --yaml` and `export` do. It reads them through Microsoft Graph
(`GET /beta/security/rules/detectionRules`), which is still beta only, and never changes one.

## What it needs

`CustomDetection.Read.All` on the Graph token, and a Defender XDR role that can see the rules.
The Azure CLI's own sign-in cannot ask for it unless an admin has consented the delegated
permission for the Azure CLI's app, so use a profile with an app registration of your own that
has it.

## Reading them

**Load rules** reads every rule the sign-in can see, by name. Above them, how many are enabled,
disabled and turned off by Defender. The status chips and the words typed narrow what is shown
without reading again; words match a rule's name, alert, ID, tactics, techniques, query and who
changed it last.

Microsoft removes the legacy properties on 1 October 2026, and with `lastRunDetails` goes the
only report of how each run went. The sign left is a rule's status: **Auto-disabled**
(`autoDisabled`) means Defender turned the rule off itself, usually after its query failed again
and again. Such a rule is said under the count, and the rail marks the page while there is one.

## One rule

Choose a rule to see its ID, status, how often it runs and when next, the alert it raises with
its severity, tactics and techniques, who made it and who changed it last. **Copy query** puts
its query on the clipboard, and **Open in Hunting** opens it on the [Hunting](hunting.md) page to
run there.

Under them is the rule as YAML for Terraform, ready to **Copy YAML** or **Save YAML...**. What the
module cannot take as it is comes first, under **Review before committing**, and is a
`TODO(export)` comment in the file:

- A rule Defender turned off is written `disabled`, since the module allows only enabled and
  disabled: fix its query before turning it back on.
- A rule written the old way (a schedule period, a category and technique list, impacted
  assets, response actions) is converted where it can be, and what cannot be is noted, never
  dropped. So is a rule that maps no entities, which the module requires.
- A rule carrying automated actions is noted, since the module call then needs
  `allow_automated_actions = true`.

A rule's look-back, how its events become alerts, the Sentinel workspace it reads, and how its
alerts become incidents (kept out of correlation, or grouped into one) are written where they are
not what Defender does for a rule that names none, which is what the module sends too. A rule
exported without them would lose them when the module next applied it. Alerts grouped by a kind
of entity the module has no name for are noted.

**Include rule IDs (for terraform import)** (ticked to start with) keeps each rule's server ID, since the
module keys rules by it. Untick it for a backup meant to create the rules anew.

## Exporting

**Export** asks for a folder and writes the rules shown into it, one file each at
`TACTIC/RULE-NAME.yaml`: the tactic is the rule's first, in kebab case (`command-and-control/`),
or `uncategorised/`. Narrow the list first to export only some. Two rules whose names make the
same file name both survive, the second with its ID added.

Files already there are kept unless **Overwrite existing files** is ticked, and the page says how
many. Nothing is written through a link, or outside the folder chosen. After an export the page
says how many rules were written and how many files have `TODO(export)` comments to review.

The conversion is a port of the CLI's, and every case is checked in the tests against files the
CLI itself wrote.
