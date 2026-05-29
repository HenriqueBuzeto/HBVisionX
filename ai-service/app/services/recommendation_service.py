from schemas.campaign import CampaignSuggestionRequest, CampaignSuggestionResponse
from services.openai_service import OpenAIService

class RecommendationService:
    def __init__(self):
        self.openai = OpenAIService()
    
    async def suggest(self, request: CampaignSuggestionRequest) -> CampaignSuggestionResponse:
        """Suggest AI-powered campaigns based on segment data."""
        
        prompt = f"""
Suggest marketing campaigns for an optical store customer segment.

Segment: {request.segment_name}
Customer Count: {request.customer_count}
Business Goal: {request.business_goal}

Provide:
1. 3-5 suggested campaigns with objectives
2. Recommended channels (WhatsApp, Email, SMS)
3. Optimal timing
4. Expected conversion rate
5. Reasoning for recommendations

Respond in JSON format.
"""
        
        response = await self.openai.complete(prompt)
        
        return CampaignSuggestionResponse(
            suggested_campaigns=response.get("suggested_campaigns", []),
            recommended_channels=response.get("recommended_channels", ["whatsapp"]),
            optimal_timing=response.get("optimal_timing"),
            expected_conversion_rate=response.get("expected_conversion_rate"),
            reasoning=response.get("reasoning", "")
        )
