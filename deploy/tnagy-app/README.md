# tnagy.app server deployment

`.github/workflows/deploy-tnagy-app.yml` publishes the app and copies the static files to
`/home/tamas/www/CryptoDashboard` on the tnagy.app server, where nginx serves them at `/CryptoDashboard/`. It runs after the CI
workflow succeeds on `main`, after the hourly price update merges new data, and when started by hand from the Actions
tab. The copy uses `rsync --delete`, so the folder mirrors the build exactly.

## GitHub settings

The `tnagy.app` environment of this repository must provide:

- variable `TNAGY_APP_HOST`: the host name or address
- variable `TNAGY_APP_USER`: the SSH user, which must be able to write to `/home/tamas/www/CryptoDashboard`
- secret `TNAGY_APP_SSH_KEY`: a private key whose public half is in the user's `~/.ssh/authorized_keys` on the host
- secret `TNAGY_APP_KNOWN_HOSTS`: the host's public keys, for example the output of `ssh-keyscan <host>`

## Host setup, once

The nginx site, its TLS certificate and the landing page are set up by the SignChain repository (`deploy/ovh/`).
CryptoDashboard adds its locations to that site:

```
sudo install -m 644 deploy/tnagy-app/nginx-cryptodashboard.conf /etc/nginx/snippets/cryptodashboard.conf
```

Then add this line inside the `listen 443` server block of `/etc/nginx/sites-available/signchain`, and reload:

```
    include /etc/nginx/snippets/cryptodashboard*.conf;
```

```
sudo nginx -t && sudo systemctl reload nginx
```

SignChain's copy of that site file (`deploy/ovh/nginx-signchain.conf`) already has this line, so copying it to the host
keeps CryptoDashboard served. The landing page `/home/tamas/www/index.html`, which links to both apps, is kept there too
(`deploy/ovh/www-index.html`). Neither deployment pipeline writes to it.
