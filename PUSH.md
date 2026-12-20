# Getting this onto GitHub

The build workflow is the only thing that turns this source into an APK, and it
needs to live in a GitHub repository. Creating that repository needs a permission
this assistant's GitHub connection does not have (`createRepository` is refused),
so it is the one step that has to happen from your side. It takes about 20 seconds.

## Do this once

1. On your phone, open <https://github.com/new>.
2. Repository name: `THE-LAST-LIFT` — exactly that spelling.
3. **Public**. Do **not** tick "Add a README", ".gitignore" or "license" — the
   repository must start empty or the first push conflicts.
4. Tap **Create repository**.
5. On the new repository page: **Settings → GitHub Apps** (or your account's
   *Settings → Applications → Configure*) and make sure the app used by this
   assistant has access to `THE-LAST-LIFT`. If the app is set to "Only select
   repositories", add this one to the list.
6. Say "repo ready" in the chat. The project is already committed locally — it
   gets pushed and the first Android build is started immediately.

## If the app cannot be granted access

Use the ZIP. On any computer:

```
git init -b main
git add -A
git commit -m "THE LAST LIFT phase 1"
git remote add origin https://github.com/<you>/THE-LAST-LIFT.git
git push -u origin main
```

Then add the two secrets and run **Android Build**.

## Then, always

**Settings → Secrets and variables → Actions → New repository secret**

- `UNITY_EMAIL`
- `UNITY_PASSWORD`  (letters and numbers only)
