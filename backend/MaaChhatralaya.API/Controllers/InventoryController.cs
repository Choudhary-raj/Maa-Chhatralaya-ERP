using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using MaaChhatralaya.API.Models;
using MaaChhatralaya.Application.Contracts;
using MaaChhatralaya.Application.DTOs.Inventory;
using MaaChhatralaya.Domain.Entities;

namespace MaaChhatralaya.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN,ACCOUNTANT")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(
        IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [Authorize(Roles = "SUPER_ADMIN,ADMIN,WARDEN")]
    [HttpPost]
    public async Task<IActionResult> Create(
        CreateInventoryItemRequest request)
    {
        var item = new InventoryItem
        {
            ItemName = request.ItemName,
            Category = request.Category,
            SerialNumber = request.SerialNumber,
            Quantity = request.Quantity,
            PurchaseDate = request.PurchaseDate
        };

        await _inventoryService.CreateAsync(item);

        return Ok(
            ApiResponse<bool>
                .SuccessResponse(
                    true,
                    "Inventory item created successfully."));
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items =
            await _inventoryService.GetAllAsync();

        return Ok(
            ApiResponse<IEnumerable<InventoryItem>>
                .SuccessResponse(
                    items,
                    "Inventory retrieved successfully."));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(
        long id)
    {
        var item =
            await _inventoryService.GetByIdAsync(id);

        if (item is null)
        {
            return NotFound(
                ApiResponse<object>
                    .FailureResponse(
                        "Inventory item not found."));
        }

        return Ok(
            ApiResponse<InventoryItem>
                .SuccessResponse(
                    item,
                    "Inventory item retrieved successfully."));
    }
}