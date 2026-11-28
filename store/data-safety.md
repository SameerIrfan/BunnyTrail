# Data safety form — suggested answers (verify against the SDK versions you ship)

Based on Google's published disclosures for the Google Mobile Ads SDK (AdMob), the UMP consent SDK and Google Play Billing. The game itself collects nothing off-device.

**Does your app collect or share any of the required user data types?** Yes (via the AdMob SDK)

**Is all of the user data collected by your app encrypted in transit?** Yes

**Do you provide a way for users to request that their data is deleted?** Yes — via contact email / Google ad settings (no account exists in the game)

| Data type | Collected | Shared | Purpose | Optional? |
|---|---|---|---|---|
| Location → Approximate location (IP) | Yes | Yes | Advertising or marketing, Fraud prevention | Not optional |
| App activity → App interactions | Yes | Yes | Advertising, Analytics | Not optional |
| App info & performance → Crash logs, Diagnostics | Yes | Yes | Analytics, Fraud prevention | Not optional |
| Device or other IDs → Device or other IDs (advertising ID) | Yes | Yes | Advertising or marketing, Fraud prevention, Analytics | Not optional |
| Financial info → Purchase history | Yes (Google Play) | No | App functionality | Not optional |

**Advertising ID declaration:** Yes, the app uses an advertising ID (for advertising and analytics).
**Ads declaration:** Yes, the app contains ads.
**Target audience:** 13–15, 16–17, 18+ (general audience; not designed for children).
