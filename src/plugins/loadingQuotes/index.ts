/*
 * Vencord, a modification for Discord's desktop app
 * Copyright (c) 2022 Vendicated and contributors
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

import { definePluginSettings } from "@api/Settings";
import { Devs } from "@utils/constants";
import { Logger } from "@utils/Logger";
import definePlugin, { OptionType } from "@utils/types";
import presetQuotesText from "file://quotes.txt";

const presetQuotes = presetQuotesText.split("\n").map(quote => /^\s*[^#\s]/.test(quote) && quote.trim()).filter(Boolean) as string[];
const noQuotesQuote = "Tüm yükleme sözlerini gerçekten devre dışı mı bıraktın? Ne kadar da soytarısın...";

const settings = definePluginSettings({
    replaceEvents: {
        description: "Bu eklenti, özel etkinlik temalı sözlerin bulunduğu etkinlikler sırasında da uygulansın mı? (örn. Cadılar Bayramı)",
        type: OptionType.BOOLEAN,
        displayName: "Etkinlik Sözlerini Değiştir",
        default: true
    },
    enablePluginPresetQuotes: {
        description: "Bu eklentinin sunduğu hazır sözleri etkinleştir",
        type: OptionType.BOOLEAN,
        displayName: "Eklentinin Hazır Sözleri",
        default: true
    },
    enableDiscordPresetQuotes: {
        description: "Discord'un hazır sözlerini etkinleştir (etkinlikler sırasında etkinlik sözleri dahil)",
        type: OptionType.BOOLEAN,
        displayName: "Discord'un Hazır Sözleri",
        default: false
    },
    additionalQuotes: {
        description: "Görünebilecek ek özel sözler; aşağıdaki ayırıcıyla ayrılır",
        type: OptionType.STRING,
        displayName: "Ek Sözler",
        default: "",
        multiline: true
    },
    additionalQuotesDelimiter: {
        description: "Ek sözler için ayırıcı",
        type: OptionType.STRING,
        displayName: "Ek Söz Ayırıcısı",
        default: "|",
    },
});

export default definePlugin({
    name: "LoadingQuotes",
    description: "Discord'un yükleme sözlerini değiştirir",
    tags: ["Appearance", "Fun", "Customisation"],
    authors: [Devs.Ven, Devs.KraXen72, Devs.UlyssesZhan],

    settings,

    patches: [
        {
            find: "#{intl::LOADING_DID_YOU_KNOW}",
            replacement: [
                {
                    match: /_loadingText.+?(?=(\i)\[.{0,10}\.random)/,
                    replace: "$&$self.mutateQuotes($1),"
                },
                {
                    match: /_eventLoadingText.+?(?=(\i)\[.{0,10}\.random)/,
                    replace: "$&$self.mutateQuotes($1),",
                    predicate: () => settings.store.replaceEvents
                }
            ]
        },
    ],

    mutateQuotes(quotes: string[]) {
        try {
            const { enableDiscordPresetQuotes, additionalQuotes, additionalQuotesDelimiter, enablePluginPresetQuotes } = settings.store;

            if (!enableDiscordPresetQuotes)
                quotes.length = 0;


            if (enablePluginPresetQuotes)
                quotes.push(...presetQuotes);

            quotes.push(...additionalQuotes.split(additionalQuotesDelimiter).filter(Boolean));

            if (!quotes.length)
                quotes.push(noQuotesQuote);
        } catch (e) {
            new Logger("LoadingQuotes").error("Failed to mutate quotes", e);
        }
    }
});
