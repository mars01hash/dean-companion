from datetime import datetime, timedelta

import pytest
from fastapi.testclient import TestClient
from pydantic import ValidationError

from app.config import Settings, get_settings
from app.main import create_app
from app.models import HealthResponse


@pytest.fixture
def client() -> TestClient:
    app = create_app()
    app.dependency_overrides[get_settings] = lambda: Settings(app_env="test", _env_file=None)
    return TestClient(app)


def test_health_returns_healthy_in_camel_case(client: TestClient) -> None:
    response = client.get("/health")

    assert response.status_code == 200
    body = response.json()
    assert body["status"] == "Healthy"
    assert body["service"] == "deen-companion-ai-service"
    assert body["environment"] == "test"
    assert "timestampUtc" in body
    assert "timestamp_utc" not in body


def test_health_timestamp_is_utc(client: TestClient) -> None:
    body = client.get("/health").json()

    timestamp = datetime.fromisoformat(body["timestampUtc"])
    assert timestamp.utcoffset() == timedelta(0)


def test_api_models_reject_unknown_fields() -> None:
    with pytest.raises(ValidationError):
        HealthResponse.model_validate(
            {
                "status": "Healthy",
                "service": "x",
                "version": "0",
                "environment": "test",
                "timestampUtc": "2026-12-04T00:00:00Z",
                "unexpected": True,
            }
        )


def test_settings_read_from_environment(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setenv("APP_ENV", "staging")
    monkeypatch.setenv("INTERNAL_API_KEY", "not-a-real-key")

    settings = Settings(_env_file=None)

    assert settings.app_env == "staging"
    assert settings.internal_api_key is not None
    # Secrets are masked when printed or logged.
    assert "not-a-real-key" not in repr(settings)
