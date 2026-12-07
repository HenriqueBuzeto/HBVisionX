using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.OS.DTOs;
using OticaSaas.Application.OS.UseCases;

using OticaSaas.Api.Security;

namespace OticaSaas.Api.Controllers.OS;

[ApiController]
[Route("api/v1/branches/{branchId:guid}/optical-service-orders")]
[Authorize]
public class OpticalServiceOrdersController : ControllerBase
{
    private readonly IOpticalServiceOrderUseCases _useCases;

    public OpticalServiceOrdersController(IOpticalServiceOrderUseCases useCases)
    {
        _useCases = useCases;
    }

    [HttpPost]
    [RequirePermission(Permissions.OS.Create)]
    // [Authorize]
    public async Task<IActionResult> Create(
        [FromRoute] Guid branchId,
        [FromBody] CreateOpticalServiceOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _useCases.CreateAsync(branchId, request, idempotencyKey, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { branchId, id = result.Id }, result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Idempotency conflict"))
        {
            return Conflict(new ApiErrorResponse("SERVICE_ORDER_IDEMPOTENCY_CONFLICT", "A mesma chave de idempotência foi utilizada para outra requisição.", ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse("SERVICE_ORDER_INVALID_OPERATION", ex.Message));
        }
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.OS.Edit)]
    // [Authorize]
    public async Task<IActionResult> Update(
        [FromRoute] Guid branchId,
        [FromRoute] Guid id,
        [FromBody] UpdateOpticalServiceOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _useCases.UpdateAsync(branchId, id, request, cancellationToken);
            return Ok(result);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return Conflict(new ApiErrorResponse("SERVICE_ORDER_CONCURRENCY_CONFLICT", "A OS foi alterada por outro usuário. Atualize a tela antes de continuar."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse("SERVICE_ORDER_INVALID_OPERATION", ex.Message));
        }
    }

    [HttpGet]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> List(
        [FromRoute] Guid branchId,
        [FromQuery] Guid? sellerId,
        [FromQuery] string? status,
        [FromQuery] string? operationalGroup,
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? labSupplierId,
        [FromQuery] bool? overdue,
        [FromQuery] DateTimeOffset? expectedFrom,
        [FromQuery] DateTimeOffset? expectedTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? sortKey = null,
        [FromQuery] string? sortOrder = null,
        CancellationToken cancellationToken = default)
    {
        var results = await _useCases.ListAsync(branchId, sellerId, status, operationalGroup, customerId, labSupplierId, overdue, expectedFrom, expectedTo, page, pageSize, sortKey, sortOrder, cancellationToken);
        return Ok(results);
    }

    [HttpGet("summary")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetSummary([FromRoute] Guid branchId, CancellationToken cancellationToken)
    {
        var summary = await _useCases.GetSummaryAsync(branchId, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetById([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _useCases.GetByIdAsync(branchId, id, cancellationToken);
            if (result == null) return NotFound(new ApiErrorResponse("SERVICE_ORDER_NOT_FOUND", "Ordem de serviço não encontrada."));
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.GetType().Name, message = ex.Message, stack = ex.StackTrace, inner = ex.InnerException?.Message });
        }
    }

    [HttpGet("{id:guid}/timeline")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetTimeline([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var timeline = await _useCases.GetTimelineAsync(branchId, id, cancellationToken);
        return Ok(timeline);
    }

    [HttpGet("{id:guid}/inspections")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetInspections([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var inspections = await _useCases.GetInspectionsAsync(branchId, id, cancellationToken);
        return Ok(inspections);
    }

    [HttpGet("{id:guid}/remakes")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetRemakes([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var remakes = await _useCases.GetRemakesAsync(branchId, id, cancellationToken);
        return Ok(remakes);
    }

    [HttpPost("{id:guid}/transitions/await-frame")]
    [RequirePermission(Permissions.OS.Edit)]
    // [Authorize]
    public async Task<IActionResult> TransitionToAwaitFrame([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToAwaitFrameAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/ready-for-lab")]
    [RequirePermission(Permissions.OS.LabManage)]
    // [Authorize]
    public async Task<IActionResult> TransitionToReadyForLab([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToReadyForLabAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/send-to-lab")]
    [RequirePermission(Permissions.OS.LabManage)]
    // [Authorize]
    public async Task<IActionResult> TransitionToSendToLab([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] SendToLabRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToSendToLabAsync(branchId, id, request.Version, request.LabSupplierId, request.ExternalOrderNumber, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/confirm-lab-start")]
    [RequirePermission(Permissions.OS.LabManage)]
    // [Authorize]
    public async Task<IActionResult> TransitionToConfirmLabStart([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToConfirmLabStartAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/receive-from-lab")]
    [RequirePermission(Permissions.OS.LabManage)]
    // [Authorize]
    public async Task<IActionResult> TransitionToReceiveFromLab([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToReceiveFromLabAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/start-inspection")]
    [RequirePermission(Permissions.OS.InspectionExecute)]
    // [Authorize]
    public async Task<IActionResult> TransitionToInspection([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToInspectionAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/inspections")]
    [RequirePermission(Permissions.OS.InspectionExecute)]
    // [Authorize]
    public async Task<IActionResult> AddInspection([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] AddInspectionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.AddInspectionAsync(branchId, id, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/ready-for-delivery")]
    [RequirePermission(Permissions.OS.Deliver)]
    // [Authorize]
    public async Task<IActionResult> TransitionToReadyForDelivery([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToReadyForDeliveryAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/deliver")]
    [RequirePermission(Permissions.OS.Deliver)]
    // [Authorize]
    public async Task<IActionResult> TransitionToDeliver([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.TransitionToDeliverAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/hold")]
    [RequirePermission(Permissions.OS.Edit)]
    // [Authorize]
    public async Task<IActionResult> Hold([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] HoldRequest request, CancellationToken cancellationToken)
    {
        await _useCases.HoldAsync(branchId, id, request.Version, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/resume")]
    [RequirePermission(Permissions.OS.Edit)]
    // [Authorize]
    public async Task<IActionResult> Resume([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] TransitionRequest request, CancellationToken cancellationToken)
    {
        await _useCases.ResumeAsync(branchId, id, request.Version, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/transitions/cancel")]
    [RequirePermission(Permissions.OS.Cancel)]
    // [Authorize]
    public async Task<IActionResult> Cancel([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] CancelRequest request, CancellationToken cancellationToken)
    {
        await _useCases.CancelAsync(branchId, id, request.Version, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/remakes")]
    [RequirePermission(Permissions.OS.LabManage)]
    // [Authorize]
    public async Task<IActionResult> AddRemake([FromRoute] Guid branchId, [FromRoute] Guid id, [FromBody] AddRemakeRequest request, CancellationToken cancellationToken)
    {
        await _useCases.AddRemakeAsync(branchId, id, request, cancellationToken);
        return NoContent();
    }

    [HttpGet("ready-for-checkout")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetReadyForCheckout([FromRoute] Guid branchId, [FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await _useCases.GetReadyForCheckoutAsync(branchId, search, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}/checkout-preview")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetCheckoutPreview([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var result = await _useCases.GetCheckoutPreviewAsync(branchId, id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/checkout")]
    [RequirePermission(Permissions.OS.Edit)]
    // [Authorize]
    public async Task<IActionResult> Checkout(
        [FromRoute] Guid branchId,
        [FromRoute] Guid id,
        [FromBody] CheckoutOpticalServiceOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _useCases.CheckoutAsync(branchId, id, request, idempotencyKey, cancellationToken);
            return Ok(result);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
        {
            return Conflict(new ApiErrorResponse("SERVICE_ORDER_CONCURRENCY_CONFLICT", "A Ordem de Serviço foi alterada por outro usuário.", ex.Message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ApiErrorResponse("SERVICE_ORDER_CHECKOUT_ERROR", ex.Message));
        }
    }

    [HttpGet("{id:guid}/pdf/technical")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetTechnicalPdf([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var detail = await _useCases.GetByIdAsync(branchId, id, cancellationToken);
        if (detail == null) return NotFound();

        var html = $@"
<html>
<head><style>body {{ font-family: sans-serif; padding: 20px; }} .header {{ border-bottom: 2px solid #333; padding-bottom: 10px; }}</style></head>
<body>
<div class='header'>
  <h2>ORDEM DE SERVIÇO TÉCNICA (LABORATÓRIO) #{detail.OrderNumber}</h2>
  <p>Status: {detail.Status} | Prazo: {detail.Prescription?.PrescriptionDate}</p>
</div>
<h3>DADOS DO PACIENTE: {detail.Customer?.Name}</h3>
<h3>PRESCRIÇÃO ÓPTICA</h3>
<table border='1' width='100%' cellpadding='6'>
  <tr><th>Olho</th><th>Esférico</th><th>Cilíndrico</th><th>Eixo</th><th>Adição</th></tr>
  <tr><td>OD</td><td>{detail.Prescription?.RightEye?.Sphere}</td><td>{detail.Prescription?.RightEye?.Cylinder}</td><td>{detail.Prescription?.RightEye?.Axis}</td><td>{detail.Prescription?.RightEye?.Addition}</td></tr>
  <tr><td>OE</td><td>{detail.Prescription?.LeftEye?.Sphere}</td><td>{detail.Prescription?.LeftEye?.Cylinder}</td><td>{detail.Prescription?.LeftEye?.Axis}</td><td>{detail.Prescription?.LeftEye?.Addition}</td></tr>
</table>
<h3>MEDIDAS DE MONTAGEM</h3>
<p>DNP OD: {detail.Measurements?.DnpRight} mm | DNP OE: {detail.Measurements?.DnpLeft} mm | Altura OD: {detail.Measurements?.RightHeight} mm | Altura OE: {detail.Measurements?.LeftHeight} mm</p>
<h3>ARMAÇÃO & LENTES</h3>
<p>Armação: {detail.Frame?.Brand} - {detail.Frame?.Model} (A: {detail.Frame?.MeasureA} B: {detail.Frame?.MeasureB} DBL: {detail.Frame?.Dbl})</p>
</body>
</html>";
        return Content(html, "text/html");
    }

    [HttpGet("{id:guid}/pdf/customer")]
    [RequirePermission(Permissions.OS.View)]
    // [Authorize]
    public async Task<IActionResult> GetCustomerPdf([FromRoute] Guid branchId, [FromRoute] Guid id, CancellationToken cancellationToken)
    {
        var detail = await _useCases.GetByIdAsync(branchId, id, cancellationToken);
        if (detail == null) return NotFound();

        var html = $@"
<html>
<head><style>body {{ font-family: sans-serif; padding: 20px; }} .header {{ border-bottom: 2px solid #333; padding-bottom: 10px; }}</style></head>
<body>
<div class='header'>
  <h2>COMPROVANTE DE ORDEM DE SERVIÇO #{detail.OrderNumber}</h2>
  <p>Cliente: {detail.Customer?.Name} | Vendedor: {detail.Seller?.Name}</p>
</div>
<h3>RESUMO COMERCIAL DO ATENDIMENTO</h3>
<p>Valor Total: R$ {detail.NetAmount:F2}</p>
<p>Status: {detail.Status}</p>
</body>
</html>";
        return Content(html, "text/html");
    }
}
