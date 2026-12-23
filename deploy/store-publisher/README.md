# Store publisher

The app registration the release workflow signs in to Partner Center as, to send each release's
package of My SOC Shift to the Microsoft Store (the **store** job in
[release.yml](../../.github/workflows/release.yml)). It is not for the app's own sign-in: that is
[app-registration](../app-registration/README.md).

It has no API permissions. Partner Center gives it the Manager role on the developer account,
which only lets it manage the account's apps there, and that is a click in Partner Center, not
something Terraform can do. Its one credential is a client secret, kept in the repository's
`microsoft-store` environment, which asks for approval before a job can use it and only lets a
release tag's run ask.

## Making it

With the Azure CLI signed in to the tenant linked to the Partner Center account, by someone who
can create app registrations:

```sh
terraform init -backend-config="path=<a folder of your own>/store-publisher.tfstate"
terraform apply
```

The state holds the client secret: keep it outside the repository, where only you can read it.

Then, in Partner Center, open **Account settings**, **User management**, **Microsoft Entra
applications**, add `my-soc-shift-store-publisher` and give it the **Manager** role.

## The repository's secrets

The `microsoft-store` environment holds four secrets, each piped straight from Terraform or typed,
so none is ever printed:

```sh
repo=libre-devops/my-soc-shift
terraform output -raw tenant_id | gh secret set MSSTORE_TENANT_ID --env microsoft-store --repo "$repo"
terraform output -raw client_id | gh secret set MSSTORE_CLIENT_ID --env microsoft-store --repo "$repo"
terraform output -raw client_secret | gh secret set MSSTORE_CLIENT_SECRET --env microsoft-store --repo "$repo"
gh secret set MSSTORE_SELLER_ID --env microsoft-store --repo "$repo"
```

The seller ID is Partner Center's, under **Account settings**, **Legal info**, **Account
details**; the last command asks for it.

## A new secret

The secret lasts a year (`secret_lifetime`). Before it ends, set `rotation` to something new (the
date will do) and apply, which makes a new secret with a full year of its own, then set
`MSSTORE_CLIENT_SECRET` again from the output.

## Removing it

`terraform destroy` removes the registration and its secret. Remove it from Partner Center's
Microsoft Entra applications too, and delete the `microsoft-store` environment or its secrets.
