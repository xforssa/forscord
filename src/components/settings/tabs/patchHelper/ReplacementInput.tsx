/*
 * Vencord, a Discord client mod
 * Copyright (c) 2025 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { Flex } from "@components/Flex";
import { FormSwitch } from "@components/FormSwitch";
import { Heading } from "@components/Heading";
import { Paragraph } from "@components/Paragraph";
import { ReplaceFn } from "@utils/types";
import { Parser, TextInput } from "@webpack/common";

const RegexGuide = {
    "\\i": "Tanımlayıcıları (değişken adları, sınıf adları vb.) eşleştiren özel regex kaçış dizisi",
    "$$": "Bir $ ekle",
    "$&": "Eşleşmenin tamamını ekle",
    "$`\u200b": "Eşleşmeden önceki alt dizgiyi ekle",
    "$'": "Eşleşmeden sonraki alt dizgiyi ekle",
    "$n": "n. yakalama grubunu ekle ($1, $2...)",
    "$self": "Eklenti örneğini ekle",
} as const;

export const isReplacementMethod = (source: string) => /^replace\s*\(/.test(source);

export interface ReplacementDraft {
    value: string | ReplaceFn;
    isFunction: boolean;
    error?: string;
}

interface ReplacementInputProps {
    draft: ReplacementDraft;
    onChange(draft: ReplacementDraft): void;
}

export function ReplacementInput({ draft, onChange }: ReplacementInputProps) {
    const { value, isFunction, error } = draft;

    function edit(text: string, asFunction: boolean) {
        if (!asFunction) {
            onChange({ value: text, isFunction: false });
            return;
        }

        try {
            const expression = isReplacementMethod(text.trimStart()) ? `({${text}}).replace` : `(${text})`;
            const replacement = (0, eval)(expression);
            if (typeof replacement !== "function") {
                throw new Error("Replacement must be a function");
            }
            onChange({ value: replacement, isFunction: true });
        } catch (error) {
            onChange({
                value: text,
                isFunction: true,
                error: error instanceof Error ? error.message : String(error)
            });
        }
    }

    return (
        <Flex flexDirection="column" gap={8}>
            <Heading>Değiştirme</Heading>
            <TextInput
                aria-label="Değiştirme"
                value={value.toString()}
                onChange={text => edit(text, isFunction)}
                error={error}
            />
            <FormSwitch
                value={isFunction}
                onChange={enabled => edit(value.toString(), enabled)}
                title={'"Değiştirme" alanını işlev olarak ele al'}
                description='Bu etkinse "Değiştirme" alanı işlev olarak değerlendirilir'
                hideBorder
            />
            {!isFunction && (
                <details className="vc-patch-helper-disclosure">
                    <summary>Değiştirme sözdizimi</summary>
                    <Flex flexDirection="column" gap={4}>
                        {Object.entries(RegexGuide).map(([placeholder, desc]) => (
                            <Paragraph key={placeholder}>
                                {Parser.parse("`" + placeholder + "`")}: {desc}
                            </Paragraph>
                        ))}
                    </Flex>
                </details>
            )}
        </Flex>
    );
}
