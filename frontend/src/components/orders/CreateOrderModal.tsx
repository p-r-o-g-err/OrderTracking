import { useState, type FormEvent } from 'react'
import {
    Alert,
    Button,
    Form,
    FormGroup,
    Input,
    Label,
    Modal,
    ModalBody,
    ModalFooter,
    ModalHeader,
} from 'reactstrap'
import '../../styles/components/CreateOrderModal.scss'

interface CreateOrderModalProps {
    isOpen: boolean
    isPending: boolean
    error: string | null
    onClose: () => void
    onCreate: (description: string) => void
}

const CreateOrderModal = ({
    isOpen,
    isPending,
    error,
    onClose,
    onCreate,
}: CreateOrderModalProps) => {
    const [description, setDescription] = useState('')
    const [validationError, setValidationError] = useState<string | null>(null)

    const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault()
        const value = description.trim()

        if (!value) {
            setValidationError('Please add an order description.')
            return
        }

        setValidationError(null)
        onCreate(value)
    }

    const close = () => {
        if (!isPending) {
            setDescription('')
            setValidationError(null)
            onClose()
        }
    }

    return (
        <Modal isOpen={isOpen} toggle={close} centered>
            <ModalHeader toggle={close}>
                <span className="create-order-modal__eyebrow">New shipment</span>
                <span className="create-order-modal__title">Create an order</span>
            </ModalHeader>
            <Form onSubmit={handleSubmit}>
                <ModalBody>
                    <FormGroup>
                        <Label for="order-description">What is being shipped?</Label>
                        <Input
                            id="order-description"
                            type="textarea"
                            rows={4}
                            maxLength={1000}
                            placeholder="Add a short description of the order"
                            value={description}
                            onChange={(event) => setDescription(event.target.value)}
                            invalid={Boolean(validationError)}
                            autoFocus
                        />
                        {validationError && <div className="invalid-feedback d-block">{validationError}</div>}
                        <small className="form-text text-muted">{description.length}/1,000 characters</small>
                    </FormGroup>
                    {error && <Alert color="danger" className="mb-0" fade={false}>{error}</Alert>}
                </ModalBody>
                <ModalFooter>
                    <Button color="secondary" outline onClick={close} disabled={isPending}>Cancel</Button>
                    <Button color="success" type="submit" disabled={isPending}>
                        {isPending ? 'Creating...' : 'Create order'}
                    </Button>
                </ModalFooter>
            </Form>
        </Modal>
    )
}

export default CreateOrderModal
