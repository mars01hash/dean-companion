"""FastAPI application entry point.

Run locally:  uv run uvicorn app.main:app --port 8001 --reload
"""

from datetime import UTC, datetime
from typing import Annotated

from fastapi import Depends, FastAPI

from app import __version__
from app.config import Settings, get_settings
from app.models import HealthResponse


def create_app() -> FastAPI:
    settings = get_settings()
    application = FastAPI(
        title="Deen Companion AI Service",
        version=__version__,
        # Interactive docs only outside production.
        docs_url="/docs" if settings.app_env != "production" else None,
        redoc_url=None,
        openapi_url="/openapi.json" if settings.app_env != "production" else None,
    )

    @application.get(
        "/health",
        response_model=HealthResponse,
        response_model_by_alias=True,
        tags=["Health"],
    )
    def health(settings: Annotated[Settings, Depends(get_settings)]) -> HealthResponse:
        """Liveness check. Does not call any AI provider."""
        return HealthResponse(
            status="Healthy",
            service=settings.service_name,
            version=__version__,
            environment=settings.app_env,
            timestamp_utc=datetime.now(UTC),
        )

    return application


app = create_app()
