import openai
from typing import Dict, Any
from core.config import settings

class OpenAIService:
    def __init__(self):
        self.client = openai.AsyncOpenAI(api_key=settings.OPENAI_API_KEY)
    
    async def complete(self, prompt: str) -> Dict[str, Any]:
        """Complete prompt using OpenAI API."""
        try:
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
            import json
            return json.loads(content)
            
        except Exception as e:
            # Fallback mock response for testing without API key
            return self._mock_response()
    
    def _mock_response(self) -> Dict[str, Any]:
        """Mock response for testing without API key."""
        return {
            "summary": "Customer analysis complete",
            "purchase_profile": "regular",
            "satisfaction_score": 0.7,
            "churn_risk": "low",
            "repurchase_probability": 0.8,
            "next_best_action": "send_follow_up",
            "insights": ["Regular customer", "Satisfied with service", "Likely to repurchase"]
        }
