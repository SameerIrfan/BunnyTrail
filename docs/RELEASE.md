# Bunny Trail — Release Guide (for the owner)

Everything in the game is built. This page lists **only the things you have to do** to go from the test build to Google Play, in order. Each step says exactly which file/setting to change. Claude can do every code change for you — just say "continue with RELEASE step N".

> Current state: the game uses **Google's official test ads** and the **debug signing key**. That is correct for testing on your phone. It must be switched before uploading to Google Play (steps 3–6).

---

## 1. Test the game on your phone

1. Copy `Builds/Android/BunnyTrail-1.0.0-test.apk` to your phone (USB, Google Drive, etc.) and install it (allow "install unknown apps" for your file manager when asked).
2. Play through. On first launch you may see a **consent form** (development builds pretend you're in Europe so the form can be tested). Ads show a "Test Ad" label — that's expected.
3. Tell Claude about anything you want changed.

## 2. Create your accounts (when you're happy with the game)

| Account | Where | Notes |
|---|---|---|
| Google Play Developer | play.google.com/console | US$25 once. Identity verification can take days. New **personal** accounts must run a closed test with **≥12 testers for 14 days** before production. |
| AdMob | admob.google.com | Same Google account. |
| Payments profile | inside Play Console → Setup → Payments profile | Needed for in-app purchases. |

## 3. Decide the package name (permanent!)

Currently `com.papergarden.bunnytrail` with company "Paper Garden Games" (`Assets/_Project/Scripts/Editor/ProjectSetup.cs` → `Company`, `PackageId`). Change them **before the first upload** if you want your own studio name — it can never change afterwards.

## 4. AdMob setup

1. AdMob → Apps → **Add app** → Android → "listed on a store?" **No** → name "Bunny Trail".
2. Create **2 ad units**:
   - **Rewarded** — name `rv_main` (used for hints, extra undos, ×3 coins, free coins, daily-calendar double, lucky-wheel spins, pass carrots, bonus chests and level skips).
   - **Interstitial** — name `int_level_break`.
3. AdMob → Blocking controls → **Max ad content rating: G**.
4. AdMob → **Privacy & messaging** → create and publish a **GDPR** message and a **US states** message (link your privacy policy URL from step 7).
5. Give Claude the **App ID** (`ca-app-pub-…~…`) and both **ad unit IDs** (`ca-app-pub-…/…`). Claude will put them in:
   - `ProjectSetup.cs` → `AdMobAppId`
   - `AdConfig.cs` → `ProdRewarded`, `ProdInterstitial`, and set `UseProductionIds = true`
6. **Never tap your own live ads.** Add your phone as a test device in AdMob → Settings → Test devices.

## 5. Upload key (signing)

Create once and **back it up in two places** (losing it is painful):

```powershell
& "D:\Unity\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore D:\BunnyTrail\bunnytrail-upload.keystore -alias bunnytrail -keyalg RSA -keysize 2048 -validity 18250
```

Then create `D:\BunnyTrail\keystore.properties` (this file is git-ignored, never share it):

```
storeFile=D:/BunnyTrail/bunnytrail-upload.keystore
storePassword=YOUR_STORE_PASSWORD
keyAlias=bunnytrail
keyPassword=YOUR_KEY_PASSWORD
```

The build script picks it up automatically.

## 6. Build the Google Play bundle (.aab)

```powershell
& "D:\Unity\6000.3.29f1\Editor\Unity.exe" -batchmode -quit -projectPath D:\BunnyTrail\BunnyTrail -buildTarget Android -executeMethod BunnyTrail.EditorTools.BuildScript.BuildAndroidAab -versionCode 1 -logFile D:\BunnyTrail\Builds\aab.log
```

Output: `Builds/Android/BunnyTrail-1.0.0-1.aab`. Increase `-versionCode` by 1 for every new upload.

## 7. Privacy policy & app-ads.txt

1. Host `store/privacy-policy.md` (fill in your name/email) on a site you control. Easiest: a free GitHub Pages **user site** `https://<username>.github.io/` (must be the domain root for app-ads.txt).
2. Put the URL in `MetaPopups.cs` → `SettingsPopup.PrivacyPolicyUrl` (Claude can do it).
3. Put `app-ads.txt` at `https://<your-site>/app-ads.txt` with the line AdMob gives you (AdMob → Apps → app-ads.txt).

## 8. Play Console

1. Create app → "Bunny Trail", Game, Free.
2. **App content**: privacy policy URL · Ads: **Yes** · App access: no login · Content rating questionnaire (no violence etc. → expected Everyone / PEGI 3) · Target audience **13+** (see WORKFLOW D3) · Data safety (use `store/data-safety.md`) · Advertising ID: **Yes**.
3. **Store listing**: texts from `store/listing.md`; graphics from `store/` (icon 512, feature graphic 1024×500, screenshots).
4. **Internal testing** → upload the .aab → install from Play on your phone.
5. **Monetize → In-app products** (after the first upload): create `remove_ads` (non-consumable, $2.99), `coins_small` ($0.99), `coins_medium` ($2.99), `coins_large` ($5.99) and `golden_pass` (consumable, $3.99 — unlocks the Golden track of the current 30-day Garden Pass season) — IDs must match exactly. Add license testers (Setup → License testing).
6. **Closed testing** with ≥12 testers for 14 days → **Apply for production** → staged rollout.
7. After launch: AdMob → App settings → link the app to its Play listing; check app-ads.txt is "Verified".
