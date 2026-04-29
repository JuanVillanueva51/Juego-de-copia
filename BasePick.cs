using Godot;
using System;
/*
Este codigo fue alterado para utilizar tanto 
la hitbox del body del player, como un
nuevo nodo llamado pickUpRadius
*/
public partial class BasePick : Area2D
{
	/*
	Verificar si ya se ha recodigo el pickUP*/	
	private bool collected = false;
	/*
	Inicializamos la llamada de metodos y añadimos el nodo 
	al gurpo de ´pickup*/
	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;
		AreaEntered += OnAreaEntered;

		AddToGroup("pickup");
	}
	/*
	Aqui llamamos a la funcion de collect si se encuentra el body del jugador*/
	private void OnBodyEntered(Node2D body)
	{
		if (!body.IsInGroup("player"))
			return;

		Collect(body);
	}
	/*
	Aqui lo que se hizo fue añadir el nodo
	del area del jugador dentro de un grupo global
	llamado pickup_radius. De esta manera el onAreaEntered 
	lo puede detectar y verificar si es el area de recogida 
	del jugador*/
	private void OnAreaEntered(Area2D area)
	{
		/*
		En caso de que el area de recogida sea la correcta y
		encontremos al jugador, entonces llamados a colelct*/
		if (!area.IsInGroup("pickup_radius"))
			return;

		Node player = area.GetParent();

		if (player == null || !player.IsInGroup("player"))
			return;

		Collect(player);
	}
	/*
	En collect simplemente verificamos que se haya recogido,
	llamados al pickup y lo sacamos de la Queue
	Nota: El pickUP que esta aqui no es el utilizado como tal
	el pickUP es un virtual lo cuals significa que lo sobreescribimos
	dentro de los nodos que heredan basePick por lo que los
	metodos que se llaman son los que esten dentro de esos nodos*/
	public void Collect(Node player)
	{
		if (collected)
			return;

		if (player == null)
			return;

		collected = true;

		PickUp(player);

		QueueFree();
	}

	protected virtual void PickUp(Node player)
	{
		GD.Print($"{Name} recogido");
	}
}
