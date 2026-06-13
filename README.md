# Food Feedback Bot (Microsoft Teams, .NET)

This bot supports:
- Category selection via Adaptive Card
- Rating selection
- Smart branching for positive/negative feedback
- Suggestions-only flow
- QR scan gate check (must scan meal before feedback)
- Save feedback by posting to a Power Automate HTTP trigger

## 1) Configure app settings

Update `appsettings.json`:
- `MicrosoftAppId`
- `MicrosoftAppPassword`
- `MicrosoftAppTenantId` (optional for multitenant bot)
- `QrValidation:Endpoint` and `QrValidation:ApiKey`
- `PowerAutomate:WebhookUrl`

## 2) Register bot in Azure

1. Register an Entra app (App registration) and create client secret.
2. Create an **Azure Bot** resource and connect it to your app registration.
3. Set messaging endpoint to:
   - `https://<your-host>/api/messages`
4. Enable the **Microsoft Teams** channel in Azure Bot channels.

## 3) Power Automate -> Excel pipeline

1. Create an Excel file in OneDrive/SharePoint with table columns:
   - `UserAadObjectId`
   - `UserName`
   - `SubmittedAtUtc`
   - `Category`
   - `Rating`
   - `IssueType`
   - `Comment`
2. Create a flow:
   - Trigger: **When an HTTP request is received**
   - Action: **Add a row into a table** (Excel Online)
3. Use this sample JSON schema in the trigger:

```json
{
  "type": "object",
  "properties": {
    "userAadObjectId": { "type": "string" },
    "userName": { "type": "string" },
    "submittedAtUtc": { "type": "string" },
    "category": { "type": "string" },
    "rating": { "type": ["string", "null"] },
    "issueType": { "type": ["string", "null"] },
    "comment": { "type": "string" }
  }
}
```

4. Copy Flow HTTP URL to `PowerAutomate:WebhookUrl`.

## 4) Integrate QR validation backend

The bot calls:
- `GET {QrValidation:Endpoint}/has-scanned-today?userAadObjectId=<id>`
- If response body contains `true`, feedback is allowed.

Replace this with your real meal service endpoint contract if different.

## 5) Run locally

```powershell
dotnet restore
dotnet run
```

Use Bot Framework Emulator for initial testing (if needed), then test in Teams once deployed.

## 6) Package for Teams tenant

Create Teams app manifest with:
- Bot ID = `MicrosoftAppId`
- Scopes: `personal` (recommended), optionally `team`
- Valid domains including your bot host

Upload custom app to your office Teams (or publish via Teams admin center for org-wide use).

## 7) User flow

- User starts bot -> category card
- If category is suggestions -> capture text and save
- Else -> rating
  - Brilliant/Good -> ask what user enjoyed -> save
  - Needs Improvement/Poor -> ask issue card -> ask details -> save
- If QR not scanned today -> block feedback and show warning

## Notes

- Type `reset` in chat to restart the flow.
- Current conversation state is in-memory (for first version). For production, switch to persistent state (Cosmos DB, Blob, Redis, etc.).
