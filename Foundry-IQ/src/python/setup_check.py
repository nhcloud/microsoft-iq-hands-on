"""Pre-work check: is .env filled in, and can we sign in? Creates nothing."""
from common import PROJECT_ENDPOINT, SEARCH_ENDPOINT, credential

for scope in (
    "https://search.azure.com/.default",
    "https://ai.azure.com/.default",
    "https://management.azure.com/.default",
):
    credential.get_token(scope)
    print("token acquired:", scope)

print("search: ", SEARCH_ENDPOINT)
print("project:", PROJECT_ENDPOINT)
print("Ready.")
