import { Platform } from 'react-native';
import { File, Paths } from 'expo-file-system';
import * as Sharing from 'expo-sharing';

// Web downloads the file; the phone writes it to the cache and opens the share sheet.
export async function exportCsv(filename: string, text: string) {
  // Reading the response drops the UTF-8 mark the API sends; without it Excel garbles Arabic names.
  const csv = '\uFEFF' + text.replace(/^\uFEFF/, '');
  if (Platform.OS === 'web') {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(new Blob([csv], { type: 'text/csv' }));
    link.download = filename;
    link.click();
    URL.revokeObjectURL(link.href);
    return;
  }
  const file = new File(Paths.cache, filename);
  file.create({ overwrite: true });
  file.write(csv);
  await Sharing.shareAsync(file.uri, { mimeType: 'text/csv', UTI: 'public.comma-separated-values-text' });
}
