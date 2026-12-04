"""Environment-based configuration. No secret has a real default value."""

from functools import lru_cache
from typing import Literal

from pydantic import Field, SecretStr
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    """Settings read from environment variables (and a git-ignored `.env` file)."""

    model_config = SettingsConfigDict(env_file=".env", env_file_encoding="utf-8", extra="ignore")

    app_env: Literal["development", "test", "staging", "production"] = "development"
    service_name: str = "deen-companion-ai-service"

    # Provider configuration is used from Phase 10. Empty until then.
    ai_provider: str | None = None
    ai_model: str | None = None
    ai_api_key: SecretStr | None = None

    # Shared secret the .NET backend sends as X-Internal-Api-Key (enforced from Phase 10).
    internal_api_key: SecretStr | None = Field(default=None)

    @property
    def is_development(self) -> bool:
        return self.app_env == "development"


@lru_cache
def get_settings() -> Settings:
    return Settings()
