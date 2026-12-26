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

import { classNameFactory } from "@utils/css";
import { onlyOnce } from "@utils/onlyOnce";
import { PluginNative } from "@utils/types";
import { showToast } from "@webpack/common";

import { DeeplLanguages, deeplLanguageToGoogleLanguage, GoogleLanguages, KagiLanguages } from "./languages";
import { resetLanguageDefaults, settings } from "./settings";

export const cl = classNameFactory("vc-trans-");

const Native = VencordNative.pluginHelpers.Translate as PluginNative<typeof import("./native")>;

interface GoogleData {
    translation: string;
    sourceLanguage: string;
}

interface DeeplData {
    translations: {
        detected_source_language: string;
        text: string;
    }[];
}

interface KagiData {
    translation: string;
    detected_language: {
        label: string;
    };
}

export interface TranslationValue {
    sourceLanguage: string;
    text: string;
}

// Dil adları, tarayıcının (ICU) Türkçe dil adlarıyla gösterilir. Bilinmeyen bir kod için özgün ad kullanılır.
const languageNames = (() => {
    try {
        return new Intl.DisplayNames(["tr"], { type: "language", fallback: "none" });
    } catch {
        return null;
    }
})();

function localizeLanguageName(code: string, fallback: string) {
    if (code.toLowerCase() === "auto") return "Dili algıla";

    try {
        return languageNames?.of(code.replace(/_/g, "-")) ?? fallback;
    } catch {
        return fallback;
    }
}

const localizedLanguages = new WeakMap<object, Record<string, string>>();

function localizeLanguages<T extends Record<string, string>>(languages: T): T {
    let localized = localizedLanguages.get(languages);

    if (!localized) {
        localized = Object.fromEntries(
            Object.entries(languages)
                .map(([code, name]) => [code, localizeLanguageName(code, name)] as const)
                .sort(([codeA, nameA], [codeB, nameB]) =>
                    codeA.toLowerCase() === "auto" ? -1
                        : codeB.toLowerCase() === "auto" ? 1
                            : nameA.localeCompare(nameB, "tr")
                )
        );
        localizedLanguages.set(languages, localized);
    }

    return localized as T;
}

export const getLanguages = () => {
    if (IS_WEB) {
        return localizeLanguages(GoogleLanguages);
    }
    switch (settings.store.service) {
        case "google":
            return localizeLanguages(GoogleLanguages);
        case "kagi":
            return localizeLanguages(KagiLanguages);
        default:
            return localizeLanguages(DeeplLanguages);
    }
};

export async function translate(kind: "received" | "sent", text: string): Promise<TranslationValue> {
    const translate = IS_WEB ? googleTranslate : (() => {
        switch (settings.store.service) {
            case "google":
                return googleTranslate;
            case "kagi":
                return kagiTranslate;
            default:
                return deeplTranslate;
        }
    })();

    try {
        return await translate(
            text,
            settings.store[`${kind}Input`],
            settings.store[`${kind}Output`]
        );
    } catch (e) {
        const userMessage = typeof e === "string"
            ? e
            : "Bir şeyler ters gitti. Sorun devam ederse lütfen konsolu kontrol edin veya destek sunucusundan yardım isteyin.";

        showToast({ text: userMessage, variant: "critical" });

        throw e instanceof Error
            ? e
            : new Error(userMessage);
    }
}

async function googleTranslate(text: string, sourceLang: string, targetLang: string): Promise<TranslationValue> {
    const url = "https://translate-pa.googleapis.com/v1/translate?" + new URLSearchParams({
        "params.client": "gtx",
        "dataTypes": "TRANSLATION",
        "key": "AIzaSyDLEeFI5OtFBwYBIoK_jj5m32rZK5CkCXA", // some google API key
        "query.sourceLanguage": sourceLang,
        "query.targetLanguage": targetLang,
        "query.text": text,
    });

    const res = await fetch(url);
    if (!res.ok)
        throw new Error(
            `Failed to translate "${text}" (${sourceLang} -> ${targetLang})`
            + `\n${res.status} ${res.statusText}`
        );

    const { sourceLanguage, translation }: GoogleData = await res.json();

    return {
        sourceLanguage: localizeLanguageName(sourceLanguage, GoogleLanguages[sourceLanguage] ?? sourceLanguage),
        text: translation
    };
}

function fallbackToGoogle(text: string, sourceLang: string, targetLang: string): Promise<TranslationValue> {
    return googleTranslate(
        text,
        deeplLanguageToGoogleLanguage(sourceLang),
        deeplLanguageToGoogleLanguage(targetLang)
    );
}

const showDeeplApiQuotaToast = onlyOnce(
    () => showToast({ text: "DeepL API kotası aşıldı. Google Çeviri'ye geri dönülüyor", variant: "critical" })
);

async function deeplTranslate(text: string, sourceLang: string, targetLang: string): Promise<TranslationValue> {
    if (!settings.store.deeplApiKey) {
        showToast({ text: "DeepL API anahtarı ayarlanmamış. Google'a sıfırlanıyor", variant: "critical" });

        settings.store.service = "google";
        resetLanguageDefaults();

        return fallbackToGoogle(text, sourceLang, targetLang);
    }

    // CORS jumpscare
    const { status, data } = await Native.makeDeeplTranslateRequest(
        settings.store.service === "deepl-pro",
        settings.store.deeplApiKey,
        JSON.stringify({
            text: [text],
            target_lang: targetLang,
            source_lang: sourceLang.split("-")[0]
        })
    );

    switch (status) {
        case 200:
            break;
        case -1:
            throw "DeepL API'ye bağlanılamadı: " + data;
        case 403:
            throw "Geçersiz DeepL API anahtarı veya sürümü";
        case 456:
            showDeeplApiQuotaToast();
            return fallbackToGoogle(text, sourceLang, targetLang);
        default:
            throw new Error(`Failed to translate "${text}" (${sourceLang} -> ${targetLang})\n${status} ${data}`);
    }

    const { translations }: DeeplData = JSON.parse(data);
    const src = translations[0].detected_source_language;

    return {
        sourceLanguage: localizeLanguageName(src, DeeplLanguages[src] ?? src),
        text: translations[0].text
    };
}

async function kagiTranslate(text: string, sourceLang: string, targetLang: string): Promise<TranslationValue> {
    const { status, data } = await Native.makeKagiTranslateRequest(
        settings.store.kagiSession, text, sourceLang, targetLang
    );

    switch (status) {
        case 200:
            break;
        case 401:
            throw "Geçersiz veya süresi dolmuş Kagi oturum belirteci";
        default:
            throw new Error(`Failed to translate "${text}" (${sourceLang} -> ${targetLang})\n${status} ${data}`);
    }

    const { detected_language, translation }: KagiData = data;

    return {
        sourceLanguage: detected_language.label,
        text: translation
    };
}
