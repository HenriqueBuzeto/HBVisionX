from fastapi import APIRouter, Depends, HTTPException
from schemas.crm import ClassifyResponseRequest, ClassifyResponseResponse, GenerateMessageRequest, GenerateMessageResponse
from services.sentiment_service import SentimentService
from services.message_generator_service import MessageGeneratorService
from core.security import verify_api_key

router = APIRouter()

@router.post("/classify-response", response_model=ClassifyResponseResponse)
async def classify_response(
    request: ClassifyResponseRequest,
    api_key: str = Depends(verify_api_key)
):
    """Classify customer message sentiment, intent, urgency and suggest response."""
    try:
        service = SentimentService()
        result = await service.classify(request)
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))

@router.post("/generate-message", response_model=GenerateMessageResponse)
async def generate_message(
    request: GenerateMessageRequest,
    api_key: str = Depends(verify_api_key)
):
    """Generate personalized message for CRM automation workflows."""
    try:
        service = MessageGeneratorService()
        result = await service.generate(request)
        return result
    except Exception as e:
        raise HTTPException(status_code=500, detail=str(e))
