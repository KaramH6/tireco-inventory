import { useState } from 'react';
import { useRouter } from 'expo-router';
import { api } from '@/api/client';
import { useSubmit } from '@/api/hooks';
import { PrimaryButton } from '@/components/Buttons';
import { ErrorBanner } from '@/components/ErrorBanner';
import { FormField } from '@/components/FormField';
import { Screen } from '@/components/Screen';
import type { JobDetail, OpenJobRequest } from '@/types/api';

export default function NewJob() {
  const router = useRouter();
  const [form, setForm] = useState<OpenJobRequest>({ plateNumber: '', make: '', model: '' });
  const { busy, error, fields, run } = useSubmit();
  const save = async () => {
    let job: JobDetail | undefined;
    if (await run(async () => { job = await api.post<JobDetail>('/api/jobs', form); }) && job) router.replace(`/jobs/${job.jobId}`);
  };
  const field = (key: keyof OpenJobRequest, label: string) => (
    <FormField label={label} value={form[key]} error={fields[key]?.[0]} autoCapitalize={key === 'plateNumber' ? 'characters' : 'words'} onChangeText={(v) => setForm({ ...form, [key]: v })} />
  );
  return (
    <Screen title="Open New Job" back>
      {!!error && <ErrorBanner message={error} />}
      {field('plateNumber', 'Plate number')}
      {field('make', 'Make')}
      {field('model', 'Model')}
      <PrimaryButton label="Open job" disabled={busy} onPress={save} />
    </Screen>
  );
}
