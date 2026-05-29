from fastapi import APIRouter, Depends, HTTPException
from schemas.campaign import CampaignSuggestionRequest, CampaignSuggestionResponse
from services.recommendation_service import RecommendationService
from core.security import verify_api_key

router = APIRouter()

@router.post("/suggest", response_model=CampaignSuggestionResponse)
async def suggest_campaigns(
    request: CampaignSuggestionRequest,
    api_key: str = Depends(verify_api_key)
):
    """Suggest AI-powered campaigns based on customer segment data."""
    try:
        service = RecommendationService()
        result = await service.suggest(request)
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))
