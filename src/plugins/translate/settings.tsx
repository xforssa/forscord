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
import { Button } from "@components/Button";
import { OptionType } from "@utils/types";

import { openTranslateModal } from "./TranslateModal";

export const settings = definePluginSettings({
    receivedInput: {
        type: OptionType.STRING,
        displayName: "Gelen Kaynak Dil",
        description: "Gelen mesajların çevrildiği kaynak dil",
        default: "auto",
        hidden: true
    },
    receivedOutput: {
        type: OptionType.STRING,
        displayName: "Gelen Hedef Dil",
        description: "Gelen mesajların çevrildiği hedef dil",
        default: "en",
        hidden: true
    },
    sentInput: {
        type: OptionType.STRING,
        displayName: "Giden Kaynak Dil",
        description: "Mesajlarınızın çevrildiği kaynak dil",
        default: "auto",
        hidden: true
    },
    sentOutput: {
        type: OptionType.STRING,
        displayName: "Giden Hedef Dil",
        description: "Mesajlarınızın çevrildiği hedef dil",
        default: "en",
        hidden: true
    },
    service: {
        type: OptionType.SELECT,
        displayName: "Hizmet",
        description: IS_WEB ? "Çeviri sağlayıcısı (web'de kullanılamaz)" : "Çeviri sağlayıcısı",
        hidden: IS_WEB,
        options: [
            { label: "Google Translate", value: "google", default: true },
            { label: "DeepL Free — API anahtarı gerekli", value: "deepl" },
            { label: "DeepL Pro — API anahtarı gerekli", value: "deepl-pro" },
            { label: "Kagi Translate — API anahtarı gerekli", value: "kagi" }
        ] as const,
        onChange: resetLanguageDefaults
    },
    deeplApiKey: {
        type: OptionType.STRING,
        displayName: "DeepL API Anahtarı",
        description: "DeepL API anahtarınız (deepl.com/your-account adresinden)",
        default: ""
    },
    kagiSession: {
        type: OptionType.STRING,
        displayName: "Kagi Oturum Belirteci",
        description: "Kagi oturum belirteciniz (kagi.com/settings?p=user_details adresinden)",
        default: ""
    },
    autoTranslate: {
        type: OptionType.BOOLEAN,
        displayName: "Otomatik Çeviri",
        description: "Mesajlarınızı göndermeden önce otomatik olarak çevirin. Bunu değiştirmek için çeviri düğmesine Shift+tıklayabilir veya sağ tıklayabilirsiniz",
        default: false
    },
    showAutoTranslateTooltip: {
        type: OptionType.BOOLEAN,
        displayName: "Otomatik Çeviri İpucunu Göster",
        description: "Bir mesaj otomatik çevrildiğinde sohbet çubuğundaki düğmede ipucu göster",
        default: true
    },
    manageTranslateSettings: {
        type: OptionType.COMPONENT,
        component: () => (
            <Button onClick={openTranslateModal}>
                Çeviri dillerini ve Otomatik Çeviriyi özelleştir
            </Button>
        )
    }
}, {
    deeplApiKey: {
        hidden() { return this.store.service !== "deepl" && this.store.service !== "deepl-pro"; }
    },
    kagiSession: {
        hidden() { return this.store.service !== "kagi"; }
    }
}).withPrivateSettings<{
    dismissedAutoTranslateAlert?: boolean;
}>();

export function resetLanguageDefaults() {
    if (IS_WEB || settings.store.service === "google" || settings.store.service === "kagi") {
        settings.store.receivedInput = "auto";
        settings.store.receivedOutput = "en";
        settings.store.sentInput = "auto";
        settings.store.sentOutput = "en";
    } else {
        settings.store.receivedInput = "";
        settings.store.receivedOutput = "en-us";
        settings.store.sentInput = "";
        settings.store.sentOutput = "en-us";
    }
}
