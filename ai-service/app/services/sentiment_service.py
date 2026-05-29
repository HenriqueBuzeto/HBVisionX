from schemas.crm import ClassifyResponseRequest, ClassifyResponseResponse
from services.openai_service import OpenAIService

class SentimentService:
    def __init__(self):
        self.openai = OpenAIService()
    
    async def classify(self, request: ClassifyResponseRequest) -> ClassifyResponseResponse:
        """Classify customer message sentiment, intent and urgency."""
        
        prompt = f"""
Classify this customer message from an optical store:

Message: "{request.message}"

Provide:
1. Sentiment (positive, neutral, negative)
2. Sentiment score (0-1)
3. Intent (purchase, support, complaint, inquiry, other)
4. Urgency (low, medium, high)
5. Whether it needs human intervention (true/false)
6. Suggested response (if applicable)
7. Confidence score (0-1)

Respond in JSON format.
"""
        
        response = await self.openai.complete(prompt)
        
        return ClassifyResponseResponse(
            sentiment=response.get("sentiment", "neutral"),
            sentiment_score=response.get("sentiment_score", 0.5),
            intent=response.get("intent", "inquiry"),
            urgency=response.get("urgency", "low"),
            needs_human_intervention=response.get("needs_human_intervention", False),
            suggested_response=response.get("suggested_response"),
            confidence=response.get("confidence", 0.5)
        )
