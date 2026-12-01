import { useMutation, useQueryClient } from '@tanstack/react-query';
import { CHAT_SETTINGS_QUERY_KEY, saveChatSettings } from '../../api/conversations.js';
import Checkbox from '../../components/Checkbox.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';

export default function ExplanationToggle({ enabled, loading }) {
  const queryClient = useQueryClient();
  const save = useMutation({
    mutationFn: (explanationEnabled) => saveChatSettings({ explanationEnabled }),
    onSuccess: (_, explanationEnabled) =>
      queryClient.setQueryData(CHAT_SETTINGS_QUERY_KEY, { explanationEnabled }),
  });

  return (
    <>
      <Checkbox
        label="Explicar resultados"
        checked={enabled}
        disabled={loading || save.isPending}
        onChange={(event) => save.mutate(event.target.checked)}
      />
      <ErrorMessage error={save.error} />
    </>
  );
}
