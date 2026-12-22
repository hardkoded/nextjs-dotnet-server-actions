import { redirect } from 'next/navigation'
import { getCurrentUser, signOut } from '@/actions/session'
import { clearCompleted, getTodos } from '@/actions/todo'
import { AddTodoForm } from '@/components/add-todo-form'
import { TodoItem } from '@/components/todo-item'

export default async function Home() {
  // The generated functions are plain async functions on the server, so a server component can
  // call them to read data while it renders. The cookies of the request go along.
  const user = await getCurrentUser()
  if (!user) redirect('/login')

  const todos = await getTodos()
  const done = todos.filter((todo) => todo.done).length

  return (
    <>
      <header>
        <div>
          <h1>Todos</h1>
          <p className="muted">
            Signed in as <strong>{user}</strong>
          </p>
        </div>
        {/* A C# method as a form action. */}
        <form action={signOut}>
          <button className="ghost">Sign out</button>
        </form>
      </header>

      <AddTodoForm />

      {todos.length === 0 ? (
        <p className="empty">Nothing to do yet. Add your first todo above.</p>
      ) : (
        <ul className="todos">
          {todos.map((todo) => (
            <TodoItem key={todo.id} todo={todo} />
          ))}
        </ul>
      )}

      {todos.length > 0 && (
        <div className="summary">
          <span className="muted">
            {done} of {todos.length} done
          </span>
          {done > 0 && (
            <form
              action={async () => {
                'use server'
                await clearCompleted()
              }}
            >
              <button className="ghost">Clear completed</button>
            </form>
          )}
        </div>
      )}
    </>
  )
}
