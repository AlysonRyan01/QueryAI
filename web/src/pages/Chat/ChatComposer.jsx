import { useId, useLayoutEffect, useRef, useState } from 'react';
import { ArrowUp, Square } from 'lucide-react';
import Select from '../../components/Select.jsx';
import styles from './ChatComposer.module.css';

export default function ChatComposer({ models, busy, onSend, onCancel, children }) {
  const [question, setQuestion] = useState('');
  const [chosen, setChosen] = useState(null);
  const messageId = useId();
  const message = useRef(null);
  const model = models.find((m) => m.id === chosen) ?? models.find((m) => m.isDefault) ?? models[0];
  const canSend = question.trim().length > 0 && !busy;

  useLayoutEffect(() => {
    message.current.style.height = 'auto';
    message.current.style.height = `${message.current.scrollHeight}px`;
  }, [question]);

  const send = () => {
    if (!canSend) return;
    onSend({ question, modelId: model.id });
    setQuestion('');
  };

  const sendWithKeyboard = (event) => {
    if (event.key !== 'Enter' || event.shiftKey || event.nativeEvent.isComposing) return;
    event.preventDefault();
    send();
  };

  return (
    <div className={styles.composer}>
      <label htmlFor={messageId} className="visually-hidden">
        Mensagem
      </label>
      <textarea
        id={messageId}
        ref={message}
        rows={1}
        maxLength={2000}
        placeholder="Pergunte sobre os seus dados"
        className={styles.message}
        value={question}
        onChange={(event) => setQuestion(event.target.value)}
        onKeyDown={sendWithKeyboard}
      />
      <div className={styles.toolbar}>
        <div className={styles.controls}>
          {children}
          <Select
            label="Modelo"
            className={styles.pill}
            options={models.map((m) => ({
              value: m.id,
              label: m.structuredOutput ? m.name : `${m.name} (sem formato garantido)`,
            }))}
            value={model.id}
            onChange={(event) => setChosen(event.target.value)}
          />
        </div>
        {busy ? (
          <button
            type="button"
            className={styles.send}
            aria-label="Cancelar"
            title="Cancelar"
            onClick={onCancel}
          >
            <Square size={14} fill="currentColor" aria-hidden="true" />
          </button>
        ) : (
          <button
            type="button"
            className={styles.send}
            aria-label="Enviar"
            title="Enviar"
            disabled={!canSend}
            onClick={send}
          >
            <ArrowUp size={18} aria-hidden="true" />
          </button>
        )}
      </div>
    </div>
  );
}
