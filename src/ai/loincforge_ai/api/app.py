from fastapi import FastAPI

from loincforge_ai.api.internal_token import InternalTokenMiddleware
from loincforge_ai.settings import Settings


def create_app(settings: Settings | None = None) -> FastAPI:
    """App factory. Without a valid `LOINCFORGE_INTERNAL_TOKEN` it raises, so the service never starts unguarded."""
    settings = settings or Settings()
    # No OpenAPI or docs: the contract lives in src/shared/contracts, and the service is not browsable.
    app = FastAPI(title="LOINCForge AI", docs_url=None, redoc_url=None, openapi_url=None)
    app.add_middleware(InternalTokenMiddleware, token=settings.internal_token)

    @app.get("/health")
    def health() -> dict[str, str]:
        return {"status": "ok"}

    return app
