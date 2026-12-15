namespace CityVilleDotnet.Api.Resources;

// The original ConfigureLocalization.addOverrides reads { bundle: { key: string } }.
public static class DailyDripText
{
    private static readonly Dictionary<string, string[]> Languages = new()
    {
        ["es_ES"] = ["Recompensa diaria", "Elige una recompensa gratuita cada día. No necesitas correo electrónico.", "¡Elige tu recompensa!", "Tu elección se procesa ahora en tu ciudad. Solo se permite una recompensa al día. Recarga para consultar el saldo o inventario actualizado.", "Recompensa diaria"],
        ["en_US"] = ["Daily reward", "Choose a free reward every day. No email required.", "Choose your reward!", "Your selection is processed now in your city. One reward per day. Reload to see your updated balance or inventory.", "Daily reward"],
        ["fr_FR"] = ["Récompense quotidienne", "Choisissez une récompense gratuite chaque jour. Aucun e-mail nécessaire.", "Choisissez votre récompense !", "Votre choix est traité maintenant dans votre ville. Une récompense par jour. Rechargez pour voir votre solde ou inventaire actualisé.", "Récompense quotidienne"],
        ["it_IT"] = ["Ricompensa giornaliera", "Scegli una ricompensa gratuita ogni giorno. Non serve alcuna e-mail.", "Scegli la tua ricompensa!", "La tua scelta viene elaborata ora nella tua città. Una ricompensa al giorno. Ricarica per vedere il saldo o inventario aggiornato.", "Ricompensa giornaliera"],
        ["pt_BR"] = ["Recompensa diária", "Escolha uma recompensa gratuita por dia. Não é necessário e-mail.", "Escolha sua recompensa!", "Sua escolha é processada agora na sua cidade. Uma recompensa por dia. Recarregue para ver o saldo ou inventário atualizado.", "Recompensa diária"]
    };

    public static Dictionary<string, Dictionary<string, string>> For(string locale)
    {
        var t = Languages.GetValueOrDefault(locale) ?? Languages["en_US"];
        var overrides = new Dictionary<string, Dictionary<string, string>>()
        {
            ["Dialogs"] = new()
            {
                ["DailyDrip"] = t[0],
                ["DailyDripMessage"] = t[1],
                ["DailyDripSubtitle"] = t[2],
                ["DailyDripConfirmation"] = t[3]
            },
            ["Main"] = new() { ["DripHUD_tooltip"] = t[4] }
        };
        if (locale == "es_ES")
        {
            var dialogs = overrides["Dialogs"];
            dialogs["weather-hint-showers"] = "Prepara tus paraguas.";
            dialogs["weather-lower-header-details"] = "Cuando llueva, cosecha para obtener más productos y reparte paraguas entre tus vecinos.";
            dialogs["weather-title"] = "Estación meteorológica";
            dialogs["weather-effect-label-on"] = "Efectos activados";
            dialogs["weather-effect-label-off"] = "Efectos desactivados";
            dialogs["weather-supply-harvest-bonus"] = "Cosecha con lluvia";
            dialogs["weather-supply-supply-umbrellas"] = "Reparte paraguas";
            dialogs["weather-supply-get-reward"] = "Recibe premios";
        }
        return overrides;
    }
}
