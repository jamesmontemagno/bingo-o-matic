# GitHub Pages release and migration

Pushes and pull requests build and validate the Blazor app without deploying it. A push to `main` also uploads a Pages staging artifact at `/<repository>/`; a `workflow_dispatch` from `main` builds the production-root artifact, and its deploy job targets the `production` environment. Protect that environment with required reviewers in repository settings before use.

GitHub Pages provides one site per repository, not a separate staging host. Review/download the staging artifact from the workflow run and serve it at its repository path using a static server or a separately managed HTTPS staging host; complete the checks below before dispatching production. Protect the staging host with password access and a `robots.txt` disallowing crawlers; `robots.txt` is not access control. The workflow intentionally does not deploy a staging build to the one Pages site, because that would replace the production site after cutover. Do not treat a successful build as approval to deploy. This change does not deploy the site or modify repository settings, DNS, secrets, or Azure resources.

## One-time cutover

1. Back up custom bingo sets from the app before changing hosts. Browser storage (including IndexedDB game/set data and local settings) is scoped to the exact origin. Keep the existing `https://bingo-o-matic.com` production origin and its current `www` redirect/alias policy; do not make users switch to the `github.io` hostname.
2. Verify ownership of `bingo-o-matic.com` in GitHub using the TXT record shown by GitHub's domain-verification UI. In repository **Settings → Pages**, select **GitHub Actions** as the source, set the `production` environment to require an authorized reviewer, and configure the existing custom domain. Do not remove the Azure Static Web App while the migration is being validated.
3. Before production approval, serve the staging artifact from a separate HTTPS staging origin at `/<repository>/` and complete the browser checks. A GitHub Pages repository has only one deployed site: do not deploy the staging artifact to the production custom-domain site after cutover.
4. After staging succeeds, dispatch **GitHub Pages** from `main` and enter the full commit SHA from the reviewed staging run. The workflow rejects a SHA mismatch, so the production artifact corresponds to the staged commit. Review the deployment and its generated artifact; the production job waits for approval through the protected `production` environment. The production artifact uses `/` as its base and includes `CNAME` for `bingo-o-matic.com`.
5. At the explicit cutover, point the existing apex and `www` DNS records at GitHub Pages using the current records published in GitHub's Pages documentation. Keep the existing hostname policy, wait for DNS and certificate provisioning, then enable **Enforce HTTPS** in Pages settings. Re-test both existing hostnames and redirects.

## Rollback and user data

If validation fails, do not approve the production job or change DNS. After cutover, rollback by restoring the prior DNS records and serving the preserved Azure deployment at the same production hostname; keep Azure resources and the prior deployment available until rollback is no longer needed. Returning to the exact same origin preserves the browser's origin-scoped data. Moving to a different hostname or scheme does not: users must export custom sets first, and saved games/settings may need to be recreated. The portable set file does not back up saved games.

## Release verification checklist

- [ ] Inspect the Release artifact and confirm `index.html`, `404.html`, `_framework/`, the manifest, and both service-worker files are present.
- [ ] Open the repository-path staging URL directly on a route and reload it; verify assets, print navigation, and the 404 fallback stay under `/<repository>/`.
- [ ] Install the staging PWA, play a standard game and a custom game, go offline, reload both, then reconnect and verify an update activates without clearing IndexedDB.
- [ ] On the production origin, confirm the prior installation and custom sets survive the service-worker update; verify the `www` redirect, HTTPS, and print-to-PDF.
- [ ] Complete the import/export tests and print check described in the README.

Screenshots in the pull request should show the set manager before and after the portable set controls. Provisioning the separate HTTPS staging origin, browser installation, offline reload/update, DNS/domain verification, HTTPS, actual Pages settings, and production approval are manual checks; they are intentionally not performed by this change.
