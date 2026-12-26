/*
 * Vencord, a Discord client mod
 * Copyright (c) 2025 Vendicated and contributors
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { ConfirmModal } from "@components/ConfirmModal";
import { ErrorCard } from "@components/ErrorCard";
import { UpdateLogger } from "@utils/updater";
import { openModal, Parser } from "@webpack/common";

function getErrorMessage(e: any) {
    if (!e?.code || !e.cmd)
        return "Bilinmeyen bir hata oluştu.\nLütfen tekrar deneyin veya daha fazla bilgi için konsola bakın.";

    const { code, path, cmd, stderr } = e;

    if (code === "ENOENT")
        return `\`${path}\` komutu bulunamadı.\nLütfen kurup tekrar deneyin.`;

    const extra = stderr || `Kod \`${code}\`. Daha fazla bilgi için konsola bakın.`;

    return `\`${cmd}\` çalıştırılırken bir hata oluştu:\n${extra}`;
}

export function runWithDispatch(dispatch: React.Dispatch<React.SetStateAction<boolean>>, action: () => any) {
    return async () => {
        dispatch(true);

        try {
            await action();
        } catch (e: any) {
            UpdateLogger.error(e);

            const err = getErrorMessage(e);

            openModal(props => (
                <ConfirmModal
                    {...props}
                    title="Hay aksi!"
                    confirmText="OK"
                    variant="primary"
                >
                    <ErrorCard>
                        {err.split("\n").map((line, idx) =>
                            <div key={idx}>{Parser.parse(line)}</div>
                        )}
                    </ErrorCard>
                </ConfirmModal>
            ));
        } finally {
            dispatch(false);
        }
    };
}
