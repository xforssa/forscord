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

import { downloadSettingsBackup, uploadSettingsBackup } from "@api/SettingsSync/offline";
import { Button } from "@components/Button";
import { Card } from "@components/Card";
import { Flex } from "@components/Flex";
import { Heading } from "@components/Heading";
import { Margins } from "@components/margins";
import { Paragraph } from "@components/Paragraph";
import { SettingsTab, wrapTab } from "@components/settings/tabs/BaseTab";
import { Text } from "@components/Text";

function BackupAndRestoreTab() {
    return (
        <SettingsTab>
            <Flex flexDirection="column" gap="0.5em">
                <Card variant="warning">
                    <Heading tag="h4">Uyarı</Heading>
                    <Paragraph>Bir ayar dosyasını içe aktarmak mevcut ayarlarınızın üzerine yazar.</Paragraph>
                </Card>

                <Paragraph size="md" className={Margins.bottom8}>
                    forscord ayarlarınızı JSON dosyası olarak içe ve dışa aktarabilirsiniz. Bu sayede ayarlarınızı kolayca başka bir cihaza taşıyabilir veya forscord ya da Discord'u yeniden kurduktan sonra ayarlarınızı geri yükleyebilirsiniz.
                </Paragraph>

                <Heading tag="h4">Ayar dışa aktarımı şunları içerir:</Heading>
                <Text size="md" className={Margins.bottom8}>
                    <ul>
                        <li>&mdash; Özel QuickCSS</li>
                        <li>&mdash; Tema Bağlantıları</li>
                        <li>&mdash; Eklenti Ayarları</li>
                    </ul>
                </Text>

                <Flex>
                    <Button onClick={() => uploadSettingsBackup()}>
                        Ayarları İçe Aktar
                    </Button>
                    <Button onClick={downloadSettingsBackup}>
                        Ayarları Dışa Aktar
                    </Button>
                </Flex>
            </Flex>
        </SettingsTab >
    );
}

export default wrapTab(BackupAndRestoreTab, "Yedekle ve Geri Yükle");
