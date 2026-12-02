import json
import openai
from typing import Dict, Any
from core.config import settings

class OpenAIService:
    def __init__(self):
        if not settings.OPENAI_API_KEY:
            raise RuntimeError("AI provider is not configured")
        self.client = openai.AsyncOpenAI(api_key=settings.OPENAI_API_KEY)

    async def complete(self, prompt: str) -> Dict[str, Any]:
        response = await self.client.chat.completions.create(
            model=settings.OPENAI_MODEL,
            messages=[
                {"role": "system", "content": "You are an AI assistant for optical store CRM and post-sales automation. Respond in valid JSON format."},
                {"role": "user", "content": prompt}
            ],
            temperature=settings.OPENAI_TEMPERATURE,
            response_format={"type": "json_object"}
        )
        content = response.choices[0].message.content
        result = json.loads(content or "")
        if not isinstance(result, dict):
            raise ValueError("AI provider returned an invalid response")
        return result
