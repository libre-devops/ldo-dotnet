# Expiry

The Expiry page lists the credentials that end, soonest first, so each is renewed before
something stops working: the client secrets and certificates on the tenant's app registrations,
as `ldo entra app-credentials` lists them, and the secrets, certificates and keys in the Key
Vaults you name, as `ldo keyvault expiry` does. It reads dates and states only, never a secret's
value, and changes nothing.

## What it needs

- App credentials come from Microsoft Graph (`/v1.0/applications`, and `/v1.0/servicePrincipals`
  when enterprise apps are asked for). Reading them needs `Application.Read.All`, or a directory
  role that can read app registrations, such as Application Administrator or Global Reader.
- A vault's items come from Key Vault's data plane (`https://<vault>.vault.azure.net/secrets`,
  `/certificates` and `/keys`, api-version 7.4), with a Key Vault token for the profile's cloud.
  Listing them needs a role on the vault's data, such as Key Vault Reader, or list permissions in
  its access policies. A vault's firewall can refuse the computer too. An interactive profile's
  app registration needs Azure Key Vault's `user_impersonation` permission; the Azure CLI's
  sign-in has it.

## The vaults read

Only the vaults named are read: there is no search of every vault in the tenant, on purpose. A
request to a vault you cannot read is refused and logged, and Defender for Key Vault can take a
sweep of them for someone looking around.

The **Key vaults** box takes names (`kv-app-prd`) or addresses (`https://kv-app-prd.vault.azure.net/`),
separated by commas, spaces or semicolons; the same vault named twice is read once. An address
must be a vault's own on the profile's cloud's Key Vault domain, so a token is never sent anywhere
else. The box starts with the vaults the profile names in its settings, so a team can share the
vaults it looks after:

```json
{
  "microsoft": {
    "profiles": {
      "soc": {
        "tenant_id": "00000000-0000-0000-0000-000000000000",
        "vaults": ["kv-app-prd", "kv-soc"]
      }
    }
  }
}
```

A vault that cannot be read is said under the count, with why (refused, not found, or not a
vault's name), and the others are shown as read. So is a refusal to read app registrations.

## Reading them

**Load credentials** reads the apps and every vault named, at once. **Include enterprise apps** adds
service principals, whose credentials are mostly SAML signing certificates; the tenant can hold
many, so they are read only when asked for, as the CLI's `--service-principals` does.

What is read is then shown without reading again:

- **7 days**, **30 days** (the first choice, as the CLI's) or **90 days**: those that have ended
  or end within the window. **All** shows every credential, those with no end and vault items
  turned off too.
- The filter keeps those holding every word typed, in their name, the app or vault that holds
  them, their kind or where they are.

Each credential shows where it stands (red once ended, amber while ending within the window,
green after it, grey with no end or turned off), its name, its kind, what holds it and where, how
long it has left and when it ends. A secret with no description is named by the first characters
Entra keeps of it ("begins Kx9"). A vault item turned off is never counted as ending: nothing can
use it. The count says how many were read, how many have ended and how many end within the window;
the rail marks the page while any have ended or are ending.

## A credential chosen

Choose a credential to see all of it: where it is, what holds it, its kind and name, when it
starts and ends, and for an app its app id, object id and key id, or for a vault item when it last
changed, whether it is turned on, its content type and its identifier. **Copy ID** puts the app's
id, or the vault item's identifier, on the clipboard. Choosing it again closes it.

## In the demo

The made-up tenant has five app registrations (one with none), two enterprise apps with SAML
certificates, and three vaults, dated from now so something is always ending: `kv-contoso-app`,
`kv-contoso-soc`, and `kv-contoso-finance`, which refuses as a vault with no role on it does.
