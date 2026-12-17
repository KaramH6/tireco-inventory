import { useAuth } from '@/auth/AuthContext';
import { OutlineButton } from '@/components/Buttons';
import { Screen } from '@/components/Screen';

export default function Account() {
  const { logout } = useAuth();
  return (
    <Screen title="Account">
      <OutlineButton label="Log out" onPress={logout} />
    </Screen>
  );
}
