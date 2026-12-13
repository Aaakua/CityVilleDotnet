using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class BuyConsumable(CityVilleDbContext context) : AmfService<BuyConsumableRequest>
{
    public override async Task<ASObject> HandlePacket(BuyConsumableRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.ItemName))
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.InventoryItems)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts.Where(p => p.Name == request.ItemName))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var gameItem = GameSettingsManager.Instance.GetItem(request.ItemName);
        if (gameItem is null || gameItem.Cash is < 0 || gameItem.Cost is < 0)
            return new CityVilleResponse().Error(GameErrorType.InvalidData);
        if (gameItem.GetAddFeatureDataKey() is null && gameItem.InventoryLimit > 0 &&
            (long)player.CountInventoryItem(request.ItemName) + request.Amount > gameItem.InventoryLimit)
            return new CityVilleResponse().Error(GameErrorType.InvalidState);
        var unitPrice = gameItem.Cash > 0 ? gameItem.Cash.Value : gameItem.Cost ?? 0;
        var totalPrice = (long)unitPrice * request.Amount;
        if (totalPrice > int.MaxValue) return new CityVilleResponse().Error(GameErrorType.InvalidData);

        if (gameItem.Cash > 0)
            player.RemoveCash((int)totalPrice);
        else if (gameItem.Cost > 0)
            player.RemoveCoins((int)totalPrice);
        
        player.AddItem(request.ItemName, request.Amount);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuyConsumableRequest
{
    [AmfParam(0)] public string ItemName { get; set; } = string.Empty;
    [AmfParam(1)] public int Amount { get; set; }
}

public class BuyConsumableValidator : AbstractValidator<BuyConsumableRequest>
{
    public BuyConsumableValidator()
    {
        RuleFor(x => x.ItemName).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
