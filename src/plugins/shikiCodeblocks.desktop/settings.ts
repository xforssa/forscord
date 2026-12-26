/*
 * Vencord, a modification for Discord's desktop app
 * Copyright (c) 2023 Vendicated and contributors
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
import { disableStyle, enableStyle } from "@api/Styles";
import { parseUrl } from "@utils/misc";
import { wordsFromPascal, wordsToTitle } from "@utils/text";
import { OptionType } from "@utils/types";

import { shiki } from "./api/shiki";
import { themes } from "./api/themes";
import deviconStyle from "./devicon.css?managed";
import { DeviconSetting, HighlighterSetting } from "./types";

const themeNames = Object.keys(themes) as (keyof typeof themes)[];

export type ShikiSettings = typeof settings.store;
export const settings = definePluginSettings({
    theme: {
        type: OptionType.SELECT,
        displayName: "Tema",
        description: "Varsayılan temalar",
        options: themeNames.map(themeName => ({
            label: wordsToTitle(wordsFromPascal(themeName)),
            value: themes[themeName],
            default: themes[themeName] === themes.DarkPlus,
        })),
        onChange: shiki.setTheme,
    },
    customTheme: {
        type: OptionType.STRING,
        displayName: "Özel Tema",
        description: "Özel bir vscode temasına bağlantı",
        placeholder: themes.MaterialCandy,
        onChange: value => {
            shiki.setTheme(value || settings.store.theme);
        },
    },
    tryDiscordHighlighter: {
        type: OptionType.SELECT,
        displayName: "Discord Vurgulayıcısını Dene",
        description: "Daha hafif olan varsayılan Discord vurgulayıcısını ve temasını kullan.",
        options: [
            {
                label: "Asla",
                value: HighlighterSetting.Never,
            },
            {
                label: "Discord'un vurgulayıcısı yerine Shiki'yi tercih et",
                value: HighlighterSetting.Secondary,
                default: true,
            },
            {
                label: "Shiki yerine Discord'un vurgulayıcısını tercih et",
                value: HighlighterSetting.Primary,
            },
            {
                label: "Her zaman",
                value: HighlighterSetting.Always,
            },
        ],
    },
    useDevIcon: {
        type: OptionType.SELECT,
        displayName: "Dil Simgeleri",
        description: "Kod bloklarında dil simgelerinin nasıl gösterileceği",
        options: [
            {
                label: "Devre dışı",
                value: DeviconSetting.Disabled,
            },
            {
                label: "Renksiz",
                value: DeviconSetting.Greyscale,
                default: true,
            },
            {
                label: "Renkli",
                value: DeviconSetting.Color,
            },
        ],
        onChange: (newValue: DeviconSetting) => {
            if (newValue === DeviconSetting.Disabled) disableStyle(deviconStyle);
            else enableStyle(deviconStyle);
        },
    },
    bgOpacity: {
        type: OptionType.SLIDER,
        displayName: "Arka Plan Saydamlığı",
        description: "Arka plan saydamlığı",
        markers: [0, 20, 40, 60, 80, 100],
        default: 100,
        stickToMarkers: false,
        componentProps: {
            onValueRender: null, // Defaults to percentage
        },
    },
}, {
    theme: {
        disabled() { return !!this.store.customTheme; },
    },
    customTheme: {
        isValid(value) {
            if (!value) return true;
            const url = parseUrl(value);
            if (!url) return "Geçerli bir URL olmalıdır";

            if (!url.pathname.endsWith(".json")) return "Bir JSON dosyası olmalıdır";

            return true;
        },
    }
});
