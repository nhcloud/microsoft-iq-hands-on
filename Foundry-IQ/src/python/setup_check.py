"""Pre-work check: is .env filled in, and can we sign in? Creates nothing."""
import base64
import json

from common import PROJECT_ENDPOINT, SEARCH_ENDPOINT, credential

for scope in (
    "https://search.azure.com/.default",
    "https://ai.azure.com/.default",
    "https://management.azure.com/.default",
):
    token = credential.get_token(scope).token
    print("token acquired:", scope)

# The roles in the setup guide must belong to this account
payload = token.split(".")[1]
claims = json.loads(base64.urlsafe_b64decode(payload + "=" * (-len(payload) % 4)))
name = claims.get("unique_name", "not a user account")
print(f"signed in as: {name} (object ID {claims['oid']})")
print("search: ", SEARCH_ENDPOINT)
print("project:", PROJECT_ENDPOINT)
print("Ready.")
