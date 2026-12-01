import { useMutation, useQueryClient } from '@tanstack/react-query';
import { CONVERSATIONS_QUERY_KEY, deleteConversation } from '../../api/conversations.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Modal from '../../components/Modal.jsx';

export default function DeleteConversationModal({ conversation, onClose, onDeleted }) {
  const queryClient = useQueryClient();
  const finish = async () => {
    onClose();
    onDeleted(conversation.id);
    await queryClient.invalidateQueries({ queryKey: CONVERSATIONS_QUERY_KEY, exact: true });
  };
  const remove = useMutation({
    mutationFn: () => deleteConversation(conversation.id),
    onSuccess: finish,
    onError: async (error) => {
      if (error.status === 404) await finish();
    },
  });

  return (
    <Modal
      open
      title="Apagar conversa"
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button variant="danger" loading={remove.isPending} onClick={() => remove.mutate()}>
            Apagar
          </Button>
        </>
      }
    >
      <p>
        A conversa <strong>{conversation.title}</strong> e os textos salvos serão apagados. Esta
        ação não pode ser desfeita.
      </p>
      <ErrorMessage error={remove.error} />
    </Modal>
  );
}
