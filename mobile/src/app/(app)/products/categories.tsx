import { useLoad } from '@/api/hooks';
import { CatalogList } from '@/components/CatalogList';
import { ErrorBanner } from '@/components/ErrorBanner';
import { Screen } from '@/components/Screen';
import type { CategoryDto } from '@/types/api';

export default function Categories() {
  const { data, error, reload } = useLoad<CategoryDto[]>('/api/categories');
  return (
    <Screen title="Categories" back>
      {!!error && <ErrorBanner message={error} />}
      <CatalogList
        title="Product categories" path="/api/categories" idKey="categoryId"
        fields={[{ key: 'name', label: 'Name' }]} items={data ?? []} onChanged={reload}
      />
    </Screen>
  );
}
