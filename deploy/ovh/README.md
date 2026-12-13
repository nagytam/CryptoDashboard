# OVH host deployment

`.github/workflows/deploy-ovh.yml` publishes the app and copies the static files to
`/home/tamas/www/CryptoDashboard` on the OVH host, where nginx serves them at `/CryptoDashboard/`. It runs after the CI
workflow succeeds on `main`, after the hourly price update merges new data, and when started by hand from the Actions
tab. The copy uses `rsync --delete`, so the folder mirrors the build exactly.

## GitHub settings

The `ovh` environment of this repository must provide:

- variable `OVH_HOST`: the host name or address
- variable `OVH_USER`: the SSH user, which must be able to write to `/home/tamas/www/CryptoDashboard`
- secret `OVH_SSH_KEY`: a private key whose public half is in the user's `~/.ssh/authorized_keys` on the host
- secret `OVH_KNOWN_HOSTS`: the host's public keys, for example the output of `ssh-keyscan <host>`

## Host setup, once

The nginx site, its TLS certificate and the landing page are set up by the SignChain repository (`deploy/ovh/`).
CryptoDashboard adds its locations to that site:

```
sudo install -m 644 deploy/ovh/nginx-cryptodashboard.conf /etc/nginx/snippets/cryptodashboard.conf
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
