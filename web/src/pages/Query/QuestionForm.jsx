import { useState } from 'react';
import Button from '../../components/Button.jsx';
import Select from '../../components/Select.jsx';
import TextArea from '../../components/TextArea.jsx';
import { PHASE_MESSAGES } from './questionMessages.js';
import styles from './QuestionPanel.module.css';

export default function QuestionForm({ settings, phase, busy, onAsk, onCancel }) {
  const [question, setQuestion] = useState('');
  const [chosen, setChosen] = useState(null);
  const model =
    settings.models.find((m) => m.id === chosen) ??
    settings.models.find((m) => m.isDefault) ??
    settings.models[0];
  const canAsk = question.trim().length > 0 && !busy;

  const ask = () => {
    if (canAsk) onAsk({ question, modelId: model.id });
  };

  const askWithKeyboard = (event) => {
    if (event.key !== 'Enter' || !(event.ctrlKey || event.metaKey)) return;
    event.preventDefault();
    ask();
  };

  return (
    <>
      <TextArea
        label="Pergunta"
        rows={2}
        maxLength={2000}
        placeholder="Quais os cinco clientes com mais pedidos?"
        className={styles.question}
        value={question}
        onChange={(event) => setQuestion(event.target.value)}
        onKeyDown={askWithKeyboard}
      />
      <p className={styles.notice}>
        A pergunta, como você escrever, e os nomes das tabelas e colunas liberadas são enviados ao
        OpenRouter e ao provedor do modelo.
      </p>
      {settings.dataCollectionAllowed && (
        <p className={styles.warning}>
          A coleta de dados está permitida: o provedor pode guardar o que for enviado e usar em
          treinamento.
        </p>
      )}
      <Select
        label="Modelo"
        className={styles.model}
        options={settings.models.map((m) => ({
          value: m.id,
          label: m.structuredOutput ? m.name : `${m.name} (sem formato garantido)`,
        }))}
        value={model.id}
        onChange={(event) => setChosen(event.target.value)}
      />
      <div className={styles.actions}>
        <Button disabled={!canAsk} loading={phase === 'question'} onClick={ask}>
          Perguntar
        </Button>
        {phase && (
          <>
            <Button variant="secondary" onClick={onCancel}>
              Cancelar
            </Button>
            <span className={styles.progress} role="status">
              {PHASE_MESSAGES[phase]}
            </span>
          </>
        )}
      </div>
    </>
  );
}
