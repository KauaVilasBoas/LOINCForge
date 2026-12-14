import hmac

from pydantic import SecretStr
from starlette.responses import JSONResponse
from starlette.types import ASGIApp, Receive, Scope, Send

INTERNAL_TOKEN_HEADER = b"x-loincforge-internal-token"


class InternalTokenMiddleware:
    """Pure ASGI middleware: only the core, which holds the internal token, reaches the service (ADR 001).

    It runs before routing, so a caller without the token cannot tell a real path from an unknown one.
    """

    def __init__(self, app: ASGIApp, token: SecretStr) -> None:
        self.app = app
        self.token = token.get_secret_value().encode()

    async def __call__(self, scope: Scope, receive: Receive, send: Send) -> None:
        # Fail closed: every connection but the server's own lifespan events needs the token, websockets included.
        if scope["type"] == "lifespan" or self._has_token(scope):
            await self.app(scope, receive, send)
            return
        await JSONResponse({"detail": "Unauthorized"}, status_code=401)(scope, receive, send)

    def _has_token(self, scope: Scope) -> bool:
        presented = dict(scope["headers"]).get(INTERNAL_TOKEN_HEADER, b"")
        return hmac.compare_digest(presented, self.token)
